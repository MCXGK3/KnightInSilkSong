using System;
using System.Collections;
using DebugMod;
using DebugMod.UI;
using DebugMod.UI.Canvas;
using DebugMod.SaveStates;
using System.IO;

namespace KIS.Compatibility
{
    [RequiresMod(DebugMod.DebugMod.Id)]
    public class WithDebugMod : ICompatibility
    {
        public string ModName => "Debug Mod";

        public string ModId => DebugMod.DebugMod.Id;

        static Knight.PlayerData pd => Knight.PlayerData.instance;
        static Knight.HeroController hc => Knight.HeroController.UnsafeInstance;
        private static PlayMakerFSM _refKnightSlash;
        internal static PlayMakerFSM RefKnightSlash => _refKnightSlash != null ? _refKnightSlash : (_refKnightSlash = hc?.transform.Find("Attacks/Slash")?.GetComponent<PlayMakerFSM>());
        public static bool infinite_jump = false;
        private static bool _wasDebugInvincible = false;
        private static bool _wasNoclipFrozen = false;


        public void Init()
        {
            KnightInSilksong.logger.LogInfo("Debug Mod detected KIS, initializing compatibility.");

            KnightInSilksong.Instance.self_hormony.PatchAll(typeof(WithDebugMod));

            DebugMod.DebugMod.AddTranslationSheet($"Mods.io.github.shownyoung.knightinsilksong");

            SaveState.OnSave += OnSave;
            SaveState.AfterLoad += AfterLoad;

            DebugMod.DebugMod.AddTextToInfoPanel(LangKey.DEBUG_CHARACTER.InGameKey(),
                () => KnightInSilksong.IsKnight ? "Knight" : "Hornet",
                DebugMod.DebugMod.InfoPanelColumn.RIGHT
            );


            RegisterBindableFunctions();

            // Delegate Switch Character keybind handling to DebugMod
            KnightInSilksong.KeybindEnabled = false;
            string toggleKnightBindName = LangKey.SWITCH_CHARACTER.InGameKey();
            void SyncToggleBinding()
            {
                var key = KnightInSilksong.toggleButton.Value;
                var hasBinding = DebugMod.DebugMod.settings.binds.TryGetValue(toggleKnightBindName, out var binding);
                if (key == KeyCode.None)
                {
                    if (hasBinding) DebugMod.DebugMod.UpdateBind(toggleKnightBindName, null);
                }
                else if (!hasBinding || binding.Key != key)
                {
                    // KIS stores only the primary key. Leave modifiers under DebugMod's control.
                    DebugMod.DebugMod.UpdateBind(toggleKnightBindName, new DebugMod.Keybinds.Binding(binding.Modifiers, key));
                }
            }

            if (KnightInSilksong.toggleButton.Value != KeyCode.None) SyncToggleBinding();
            KnightInSilksong.toggleButton.SettingChanged += (_, _) => SyncToggleBinding();
            DebugMod.DebugMod.bindUpdated += (keybindName, binding) =>
            {
                if (keybindName != toggleKnightBindName) return;
                KnightInSilksong.toggleButton.Value = binding?.Key ?? KeyCode.None;
            };

            //TODO: insert tab before keybinds tab so we don't mess up the structure :(
            // we can hack this now with an ILManipulator or just wait for DebugMod to expose nicer ways to create UI
        }

        public void Update()
        {
            bool infiniteJump = PlayerData.instance?.infiniteAirJump ?? false;
            if (infinite_jump != infiniteJump)
            {
                infinite_jump = infiniteJump;
                pd?.SetBool(nameof(Knight.PlayerData.infiniteAirJump), infiniteJump);
            }

            bool debugInvincible = DebugMod.DebugMod.Invincible;
            if (pd != null)
            {
                if (debugInvincible)
                {
                    pd.isInvincible = true;
                    _wasDebugInvincible = true;
                }
                else if (_wasDebugInvincible)
                {
                    pd.isInvincible = false;
                    _wasDebugInvincible = false;
                }
            }

            var knight = hc;
            bool shouldFreezeKnight = KnightInSilksong.IsKnight
                && DebugMod.DebugMod.noclip
                && knight != null
                && knight.transitionState == GlobalEnums.HeroTransitionState.WAITING_TO_TRANSITION
                && SaveState.loadingSavestate == null;

            if (knight != null)
            {
                if (shouldFreezeKnight)
                {
                    knight.transform.position = DebugMod.DebugMod.noclipPos;
                    var rb = knight.GetComponent<Rigidbody2D>();
                    if (rb != null)
                    {
                        rb.constraints |= RigidbodyConstraints2D.FreezePosition;
                        rb.linearVelocity = Vector2.zero;
                    }
                    _wasNoclipFrozen = true;
                }
                else
                {
                    if (_wasNoclipFrozen)
                    {
                        var rb = knight.GetComponent<Rigidbody2D>();
                        if (rb != null)
                        {
                            rb.constraints &= ~RigidbodyConstraints2D.FreezePosition;
                        }
                        _wasNoclipFrozen = false;
                    }
                    if (KnightInSilksong.IsKnight && DebugMod.DebugMod.noclip)
                    {
                        DebugMod.DebugMod.noclipPos = knight.transform.position;
                    }
                }
            }
            else if (_wasNoclipFrozen)
            {
                _wasNoclipFrozen = false;
            }

            if (!KnightInSilksong.IsKnight) return;
            if (DebugMod.DebugMod.infiniteSilk && pd != null)
            {
                if (pd.MPCharge < pd.maxMP)
                {
                    pd.MPCharge = pd.maxMP;
                    hc?.SoulGain();
                }
            }
            Knight.HeroBox.inactive = DebugMod.DebugMod.heroColliderDisabled;
        }

        #region SaveState
        private static void OnSave(SaveState state)
        {
            if (!KnightInSilksong.IsKnight) return;
            state.data.customData["KIS.KnightPd"] = JsonUtility.ToJson(pd);
            if (hc != null)
            {
                state.data.facingRight = hc.cState.facingRight;
                state.data.facingLeft = !hc.cState.facingRight;
            }
        }

        private static void AfterLoad(SaveState state)
        {
            var stateIsKnight = state.data.customData.TryGetValue("KIS.KnightPd", out var statePdJson);
            KnightInSilksong.Instance.SetKnightActive(stateIsKnight);
            if (!stateIsKnight) return;

            JsonUtility.FromJsonOverwrite(statePdJson, pd);

            hc.transform.position = state.data.savePos;
            if (state.data.facingRight) hc.FaceRight();
            else if (state.data.facingLeft) hc.FaceLeft();

            var hud = KnightInSilksong.Instance.hud_instance.gameObject;
            FSMUtility.SendEventToGameObject(hud, "HERO LEAVE", true);
            FSMUtility.SendEventToGameObject(hud, "HERO DAMAGED", true);
            hud.transform.Find("Soul Orb/Orb Full").gameObject.SetActive(false);
            var soul = hud.transform.Find("Soul Orb").gameObject;
            // soul.SetActive(false);
            // soul.SetActive(true);
            FSMUtility.SendEventToGameObject(soul, "MP RESERVE DOWN", true);
            FSMUtility.SendEventToGameObject(soul,
                pd.GetInt(nameof(pd.MPCharge)) >= pd.GetInt(nameof(pd.maxMP)) ? "MP GAIN" : "MP LOSE", true);

            hc!.CancelDamageRecoil();
            var invPulse = hc!.GetComponent<InvulnerablePulse>();
            invPulse?.StopInvulnerablePulse();
            hc.transitionState = GlobalEnums.HeroTransitionState.WAITING_TO_TRANSITION;
            hc.cState.invulnerable = false;

            // We need to wait a few frames before clearing the HUD,
            // because DebugMod calls HUDFixes after our AfterLoad hooks fire.
            IEnumerator WaitThenClearHud()
            {
                yield return null; yield return null;
                KnightInSilksong.Instance.DisableOriHud();
            }

            hc?.StartCoroutine(WaitThenClearHud());
        }

        /// <summary>
        /// States created with Knight active on versions before 0.6.6 stored playerData separately;
        /// write this into the customData appropriately & delete the old files. 
        /// </summary>
        [HarmonyPatch(typeof(SaveStateManager), nameof(SaveStateManager.LoadSavestateFiles))]
        [HarmonyPostfix]
        private static void UpgradeLegacyStates()
        {
            for (int page = 0; page < SaveStateManager.fileStates.Count; page++)
            {
                var statePage = SaveStateManager.fileStates[page];
                for (var i = 0; i < statePage.Length; i++)
                {
                    var state = statePage[i];
                    if (state == null) continue;
                    var filePath = SaveStateManager.GetSavestatePath(page, i);
                    filePath = Path.Combine(Path.GetDirectoryName(filePath)!, "knightPD_" + Path.GetFileName(filePath));
                    try
                    {
                        if (File.Exists(filePath))
                        {
                            KnightInSilksong.logger.LogInfo($"Found knightPD file for state p{page}[{i}], upgrading...");
                            state.data.customData["KIS.KnightPd"] = File.ReadAllText(filePath);
                            SaveStateManager.SaveToFile(page, i);
                            File.Delete(filePath);
                        }
                    }
                    catch (Exception ex)
                    {
                        ex.LogDebug();
                    }
                }
            }
        }
        #endregion

        #region Replace Functions
        [HarmonyPrefix]
        [HarmonyPatch(typeof(Knight.PlayerData), nameof(Knight.PlayerData.TakeHealth), MethodType.Normal)]
        public static bool Debug_Knight_PlayerData_TakeHealth_Prefix(Knight.PlayerData __instance, ref int amount)
        {
            if (!KnightInSilksong.IsKnight) return true;

            if (DebugMod.DebugMod.infiniteHP)
            {
                amount = 0;
            }

            if (DebugMod.DebugMod.settings.LoadSavestateOnDeath
                && amount > 0
                && __instance.health + __instance.healthBlue - amount <= 0
                && SaveState.loadingSavestate == null
                && SaveStateManager.GetQuickState().IsSet())
            {
                KnightInSilksong.logger.LogInfo("Lethal damage prevented, savestate loading");
                static IEnumerator LoadQuickStateNextFrame()
                {
                    yield return null;
                    SaveStateManager.LoadState(SaveStateManager.GetQuickState());
                }
                DebugMod.DebugMod.instance.StartCoroutine(LoadQuickStateNextFrame());
                amount = 0;
            }

            return true;
        }


        [HarmonyPrefix]
        [HarmonyPatch(typeof(BindableFunctions), nameof(BindableFunctions.GiveMask), MethodType.Normal)]
        public static bool BindableFunctions_GiveMask_Prefix()
        {
            if (!KnightInSilksong.IsKnight) return true;
            if (pd?.maxHealthBase < 9)
            {
                pd.MaxHealth();
                pd.AddToMaxHealth(1);
                PlayMakerFSM.BroadcastEvent("MAX HP UP");
            }
            return false;
        }
        [HarmonyPrefix]
        [HarmonyPatch(typeof(BindableFunctions), nameof(BindableFunctions.GiveSpool), MethodType.Normal)]
        public static bool BindableFunctions_GiveSpool_Prefix()
        {
            if (!KnightInSilksong.IsKnight) return true;
            if (pd?.MPReserveMax < 99)
            {
                hc?.AddToMaxMPReserve(33);
                PlayMakerFSM.BroadcastEvent("NEW SOUL ORB");
            }
            return false;
        }
        [HarmonyPrefix]
        [HarmonyPatch(typeof(BindableFunctions), nameof(BindableFunctions.TakeAwayMask), MethodType.Normal)]
        public static bool BindableFunctions_TakeAwayMask_Prefix()
        {
            if (!KnightInSilksong.IsKnight) return true;
            if (pd?.maxHealthBase > 1)
            {
                pd.maxHealth -= 1;
                pd.maxHealthBase -= 1;
                if (!KnightInSilksong.Instance.hud_instance.gameObject.activeInHierarchy)
                    KnightInSilksong.Instance.hud_instance.gameObject.SetActive(true);
                else
                {
                    KnightInSilksong.Instance.hud_instance.gameObject.SetActive(false);
                    KnightInSilksong.Instance.hud_instance.gameObject.SetActive(true);
                }
            }
            return false;
        }
        [HarmonyPrefix]
        [HarmonyPatch(typeof(BindableFunctions), nameof(BindableFunctions.TakeAwaySpool), MethodType.Normal)]
        public static bool BindableFunctions_TakeAwaySpool_Prefix()
        {
            if (!KnightInSilksong.IsKnight) return true;
            if (pd?.MPReserveMax > 0)
            {
                pd?.MPReserveMax -= 33;
                if (!KnightInSilksong.Instance.hud_instance.gameObject.activeInHierarchy)
                    KnightInSilksong.Instance.hud_instance.gameObject.SetActive(true);
                else
                {
                    KnightInSilksong.Instance.hud_instance.gameObject.SetActive(false);
                    KnightInSilksong.Instance.hud_instance.gameObject.SetActive(true);
                }
            }
            return false;
        }
        [HarmonyPrefix]
        [HarmonyPatch(typeof(BindableFunctions), nameof(BindableFunctions.AddHealth), MethodType.Normal)]
        public static bool BindableFunctions_AddHealth_Prefix()
        {
            if (!KnightInSilksong.IsKnight) return true;
            if (pd?.health < pd.maxHealth)
            {
                hc?.AddHealth(1);
            }
            return false;
        }
        [HarmonyPrefix]
        [HarmonyPatch(typeof(BindableFunctions), nameof(BindableFunctions.TakeHealth), MethodType.Normal)]
        public static bool BindableFunctions_TakeHealth_Prefix()
        {
            if (!KnightInSilksong.IsKnight) return true;
            if (pd?.health > 1)
            {
                hc?.TakeHealth(1);
            }
            return false;
        }
        [HarmonyPrefix]
        [HarmonyPatch(typeof(BindableFunctions), nameof(BindableFunctions.AddSilk), MethodType.Normal)]
        public static bool BindableFunctions_AddSilk_Prefix()
        {
            if (!KnightInSilksong.IsKnight) return true;
            hc?.AddMPCharge(33);
            return false;
        }
        [HarmonyPrefix]
        [HarmonyPatch(typeof(BindableFunctions), nameof(BindableFunctions.TakeSilk), MethodType.Normal)]
        public static bool BindableFunctions_TakeSilk_Prefix()
        {
            if (!KnightInSilksong.IsKnight) return true;
            hc?.TakeMP(33);
            return false;
        }
        [HarmonyPrefix]
        [HarmonyPatch(typeof(BindableFunctions), nameof(BindableFunctions.Lifeblood), MethodType.Normal)]
        public static bool BindableFunctions_Lifeblood_Prefix()
        {
            //the logic is same, so do nothing
            return true;
        }
        [HarmonyPrefix]
        [HarmonyPatch(typeof(BindableFunctions), nameof(BindableFunctions.SelfDamage), MethodType.Normal)]
        public static bool BindableFunctions_SelfDamage_Prefix()
        {
            if (!KnightInSilksong.IsKnight) return true;
            if (pd == null || hc == null) return false;
            if (pd.health <= 0 || hc.cState.dead || !GameManager.instance.IsGameplayScene() || hc.cState.recoiling || hc.cState.invulnerable)
            {
                return false;
            }
            hc.TakeDamage(hc.gameObject, GlobalEnums.CollisionSide.other, 1, 1);
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BindableFunctions), nameof(BindableFunctions.KillSelf), MethodType.Normal)]
        public static bool BindableFunctions_KillSelf_Prefix()
        {
            if (!KnightInSilksong.IsKnight) return true;
            if (hc != null) hc.StartCoroutine(hc.Die());
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BindableFunctions), nameof(BindableFunctions.GiveAllSkills), MethodType.Normal)]
        public static bool BindableFunctions_GiveAllSkills_Prefix()
        {
            if (!KnightInSilksong.IsKnight) return true;
            GiveAllSkills();
            return false;
        }
        [HarmonyPrefix]
        [HarmonyPatch(typeof(BindableFunctions), nameof(BindableFunctions.IncreaseNeedleDamage), MethodType.Normal)]
        public static bool BindableFunctions_IncreaseNeedleDamage_Prefix()
        {
            if (!KnightInSilksong.IsKnight) return true;
            int num = 4;
            if (pd?.nailDamage == 0)
            {
                num = 5;
            }
            pd?.nailDamage += num;
            PlayMakerFSM.BroadcastEvent("UPDATE NAIL DAMAGE");
            return false;
        }
        [HarmonyPrefix]
        [HarmonyPatch(typeof(BindableFunctions), nameof(BindableFunctions.DecreaseNeedleDamage), MethodType.Normal)]
        public static bool BindableFunctions_DecreaseNeedleDamage_Prefix()
        {
            if (!KnightInSilksong.IsKnight) return true;
            int num = pd.nailDamage - 4;
            pd.nailDamage = Math.Max(0, num);
            PlayMakerFSM.BroadcastEvent("UPDATE NAIL DAMAGE");
            return false;
        }
        [HarmonyPrefix]
        [HarmonyPatch(typeof(BindableFunctions), nameof(BindableFunctions.ToggleHUD), MethodType.Normal)]
        public static bool BindableFunctions_ToggleHUD_Prefix()
        {
            if (!KnightInSilksong.IsKnight) return true;
            if (KnightInSilksong.Instance.hud_instance.gameObject.activeInHierarchy)
            {
                KnightInSilksong.Instance.hud_instance.gameObject.SetActive(false);
            }
            else
            {
                KnightInSilksong.Instance.hud_instance.gameObject.SetActive(true);
            }
            return false;
        }
        #endregion

        #region Adjust InfoPanel
        [HarmonyPostfix]
        [HarmonyPatch(typeof(InfoPanel), nameof(InfoPanel.AppendInfo), [typeof(string), typeof(Func<string>)])]
        public static void InfoPanel_AppendInfo_Postfix(InfoPanel __instance, string label, ref Func<string> info)
        {
            int counter = __instance.counter - 1;
            CanvasText labelText = (CanvasText)__instance.byName[$"Label{counter}"];
            CanvasText infoText = (CanvasText)__instance.byName[$"Info{counter}"];
            void KnightLabel(string ori_name, string knight_name)
            {
                labelText.OnUpdate += () =>
                {
                    labelText.Text = KnightInSilksong.IsKnight ? knight_name : ori_name;
                };
            }

            void KnightInfo(Func<string> knight_info)
            {
                infoText.OnUpdate += () =>
                {
                    if (!KnightInSilksong.IsKnight) return;
                    infoText.Text = (hc == null || pd == null) ? string.Empty : knight_info();
                };
            }
            void KnightBool(Func<bool> knight_info) => KnightInfo(() => InfoPanel.GetStringForBool(knight_info()));
            void KnightT<T>(Func<T> knight_info) => KnightInfo(() => knight_info().ToString());
            switch (label)
            {
                case "INFOPANEL_POSITION":
                    KnightInfo(() =>
                    {
                        if (hc == null) return string.Empty;
                        return $"{hc.transform.position.x:.000000#}, {hc.transform.position.y:.000000#}";
                    });
                    break;
                case "INFOPANEL_VELOCITY":
                    KnightT(() => hc.current_velocity);
                    break;
                case "INFOPANEL_HEROSTATE":
                    KnightT(() => hc.hero_state);
                    break;
                case "INFOPANEL_DAMAGESTATE":
                    KnightT(() => hc.damageMode);
                    break;
                case "INFOPANEL_NEEDLEBASE":
                    KnightLabel(labelText.Text, LangKey.DEBUG_NAIL_BASE.Localize());
                    KnightInfo(() =>
                    {
                        var slash = RefKnightSlash;
                        if (slash == null) return string.Empty;
                        int damageDealt = slash.FsmVariables.GetFsmInt("damageDealt")?.Value ?? 0;
                        float multiplier = slash.FsmVariables.GetFsmFloat("Multiplier")?.Value ?? 1f;
                        return $"{damageDealt} (Flat {pd.nailDamage}, x{multiplier})";
                    });
                    break;
                case "INFOPANEL_HEALTH":
                    KnightInfo(() => $"{pd.health} / {pd.maxHealth}");
                    break;
                case "INFOPANEL_SILK":
                    KnightLabel(labelText.Text, LangKey.DEBUG_SOUL.Localize());
                    KnightT(() => (pd.MPCharge + pd.MPReserve));
                    break;
                case "INFOPANEL_TRANSITIONSTATE":
                    KnightInfo(() => hc.transitionState switch
                    {
                        GlobalEnums.HeroTransitionState.WAITING_TO_TRANSITION => string.Format(DebugMod.Helpers.Localization.Get("INFOPANEL_TRANSITIONSTATE_DONEFORMAT"), Math.Round(DebugMod.DebugMod.GetLoadTime(), 2)),
                        GlobalEnums.HeroTransitionState.EXITING_SCENE => DebugMod.Helpers.Localization.Get("INFOPANEL_TRANSITIONSTATE_EXITING"),
                        GlobalEnums.HeroTransitionState.WAITING_TO_ENTER_LEVEL => DebugMod.Helpers.Localization.Get("INFOPANEL_TRANSITIONSTATE_WAITINGTOENTER"),
                        GlobalEnums.HeroTransitionState.ENTERING_SCENE => DebugMod.Helpers.Localization.Get("INFOPANEL_TRANSITIONSTATE_ENTERING"),
                        GlobalEnums.HeroTransitionState.DROPPING_DOWN => DebugMod.Helpers.Localization.Get("INFOPANEL_TRANSITIONSTATE_DROPPINGDOWN"),
                        _ => DebugMod.Helpers.Localization.Get("INFOPANEL_UNKNOWN"),
                    });
                    break;
                case "INFOPANEL_ATTACKING":
                    KnightBool(() => hc.cState.attacking);
                    break;
                case "INFOPANEL_SPRINTING":
                    KnightLabel(labelText.Text, LangKey.DEBUG_DASHING.Localize());
                    KnightBool(() => hc.cState.dashing || hc.cState.shadowDashing);
                    break;
                case "INFOPANEL_JUMPING":
                    KnightBool(() => (hc.cState.jumping || hc.cState.doubleJumping));
                    break;
                case "INFOPANEL_FALLING":
                    KnightBool(() => hc.cState.falling);
                    break;
                case "INFOPANEL_HARDLAND":
                    KnightBool(() => hc.cState.willHardLand);
                    break;
                case "INFOPANEL_SWIMMING":
                    KnightBool(() => hc.cState.swimming);
                    break;
                case "INFOPANEL_RECOILING":
                    KnightBool(() => hc.cState.recoiling);
                    break;
                case "INFOPANEL_SOARING":
                    KnightLabel(labelText.Text, LangKey.DEBUG_SUPERDASHING.Localize());
                    KnightBool(() => hc.cState.superDashing);
                    break;
                case "INFOPANEL_WALLSTATES":
                    KnightInfo(() =>
                        (hc.touchingWallL ? "<" : "‒") +
                        (hc.cState.touchingWall ? "T" : "‒") +
                        (hc.wallLocked ? "L" : "‒") +
                        (hc.cState.wallSliding ? "S" : "‒") +
                        (hc.touchingWallR ? ">" : "‒"));
                    break;
                case "INFOPANEL_CANCAST":
                    KnightBool(() => hc.CanCast());
                    break;
                case "INFOPANEL_CANSOAR":
                    KnightLabel(labelText.Text, LangKey.DEBUG_CAN_SUPERDASH.Localize());
                    KnightBool(() => hc.CanSuperDash());
                    break;
                case "INFOPANEL_CANQUICKMAP":
                    KnightBool(() => hc.CanQuickMap());
                    break;
                case "INFOPANEL_CANINVENTORY":
                    KnightBool(() => hc.CanOpenInventory());
                    break;
                case "INFOPANEL_ACCEPTINPUT":
                    KnightBool(() => hc.acceptingInput);
                    break;
                case "INFOPANEL_CONTROLRELINQUISHED":
                    KnightBool(() => hc.controlReqlinquished);
                    break;
                case "INFOPANEL_HEROPAUSED":
                    KnightBool(() => hc.cState.isPaused);
                    break;
                case "INFOPANEL_ATBENCH":
                    KnightBool(() => pd.atBench);
                    break;
                case "INFOPANEL_INVULNERABLE":
                    KnightBool(() => hc.cState.invulnerable);
                    break;
                case "INFOPANEL_INVINCIBLE":
                    KnightBool(() => pd.isInvincible);
                    break;
            }
        }
        #endregion

        #region  KnightPanel
        [HarmonyPostfix]
        [HarmonyPatch(typeof(MainPanel), MethodType.Constructor)]
        public static void MainPanel_Postfix(MainPanel __instance)
        {
            void AppendLeveledTile(string name, Func<int> getter, Action effect, List<Texture2D> icons, bool includeLabel = true, int defaultRowWidth = 5)
            {
                CanvasPanel leveledTile = null;
                leveledTile = __instance.AppendLabeledTile(name, () =>
                {
                    var level = getter.Invoke();
                    var iconIndex = Math.Max(0, level - 1);
                    var icon = iconIndex < icons.Count ? icons[iconIndex] : null;
                    if (icon != null)
                    {
                        // ReSharper disable once AccessToModifiedClosure
                        leveledTile!.Get<CanvasImage>("Icon")?.SetImage(icon);
                    }
                    return level > 0;
                }, effect, includeLabel: includeLabel, defaultRowWidth: defaultRowWidth);
            }
            void AppendCustomImageTitle(string name, Func<bool> getter, Action effect, Texture2D icon, bool includeLabel = true, int defaultRowWidth = 5)
            {
                CanvasPanel customImageTitle = null;
                customImageTitle = __instance.AppendLabeledTile(name, () =>
                {

                    if (icon != null)
                    {
                        customImageTitle!.Get<CanvasImage>("Icon")?.SetImage(icon);
                    }
                    return getter.Invoke();
                }, effect, includeLabel: includeLabel, defaultRowWidth: defaultRowWidth);
            }
            void AppendCustomImageTitleWithSprite(string name, Func<bool> getter, Action effect, Sprite icon, bool includeLabel = true, int defaultRowWidth = 5)
            {
                CanvasPanel customImageTitle = null;
                customImageTitle = __instance.AppendLabeledTile(name, () =>
                {

                    if (icon != null)
                    {
                        customImageTitle!.Get<CanvasImage>("Icon")?.SetImage(icon);
                    }
                    return getter.Invoke();
                }, effect, includeLabel: includeLabel, defaultRowWidth: defaultRowWidth);
            }
            void AppendCustomImageTitleByName(string name, Func<bool> getter, Action effect, string icon_name, bool includeLabel = true, int defaultRowWidth = 5)
            {
                AppendCustomImageTitle(name, getter, effect, KISHelper.ResourceTexture(icon_name), includeLabel, defaultRowWidth);
            }

            __instance.AddTab(LangKey.DEBUG_KNIGHT.InGameKey());
            __instance.AppendSectionHeader(LangKey.DEBUG_CONTROL.InGameKey());
            __instance.AppendRow(1);
            __instance.AppendToggleControl(LangKey.SWITCH_CHARACTER.InGameKey(), () => KnightInSilksong.IsKnight, KnightInSilksong.Instance.ToggleKnight);
            __instance.AppendSectionHeader(LangKey.DEBUG_SKILL.InGameKey());
            __instance.AppendRow(1);
            __instance.AppendBasicControl(LangKey.DEBUG_ALL_SKILL.InGameKey(), GiveAllSkills);
            AppendLeveledTile(LangKey.DEBUG_DASH_NAME.InGameKey(), GetDashLevel, CycleDash,
                [KISHelper.ResourceTexture("inv_dash_cloak"), KISHelper.ResourceTexture("inv_shade_cloak")], false, 7);
            AppendCustomImageTitleByName(LangKey.DEBUG_WALL_JUMP_NAME.InGameKey(),
                                            () => pd.hasWalljump,
                                            ToggleWallJump,
                                            "inv_mantis_claw", false, 7);
            AppendCustomImageTitleByName(LangKey.DEBUG_DOUBLE_JUMP_NAME.InGameKey(),
                                            () => pd.GetBool(nameof(pd.hasDoubleJump)),
                                            ToggleDoubleJump,
                                            "inv_emperor_wings", false, 7);
            AppendLeveledTile(LangKey.DEBUG_DREAM_NAIL_NAME.InGameKey(), GetDreamNailLevel, CycleDreamNail,
                [KISHelper.ResourceTexture("inv_dream_nail"), KISHelper.ResourceTexture("inv_dream_nail_upgraded")], false, 7);
            AppendCustomImageTitleByName(LangKey.DEBUG_DREAM_GATE_NAME.InGameKey(),
                                            () => pd.GetBool(nameof(pd.hasDreamGate)),
                                            ToggleDreamGate,
                                            "inv_dream_gate", false, 7);
            AppendCustomImageTitleByName(LangKey.DEBUG_SUPER_DASH_NAME.InGameKey(),
                                            () => pd.GetBool(nameof(pd.hasSuperDash)),
                                            ToggleSuperDash,
                                            "inv_crystal_heart", false, 7);
            AppendCustomImageTitleByName(LangKey.DEBUG_ACID_SWIM_NAME.InGameKey(),
                                            () => pd.GetBool(nameof(pd.hasAcidArmour)),
                                            ToggleAcidSwim,
                                            "inv_acid_armour", false, 7);
            AppendLeveledTile(LangKey.DEBUG_SCREAM_NAME.InGameKey(), () => pd.GetInt(nameof(pd.screamLevel)), () => IncreaseSpellLevel(Spell.Scream),
                [KISHelper.ResourceTexture("inv_scream_01"), KISHelper.ResourceTexture("inv_scream_02")], false, 7);
            AppendLeveledTile(LangKey.DEBUG_FIREBALL_NAME.InGameKey(), () => pd.GetInt(nameof(pd.fireballLevel)), () => IncreaseSpellLevel(Spell.Fireball),
                [KISHelper.ResourceTexture("inv_fireball_01"), KISHelper.ResourceTexture("inv_fireball_02")], false, 7);
            AppendLeveledTile(LangKey.DEBUG_QUAKE_NAME.InGameKey(), () => pd.GetInt(nameof(pd.quakeLevel)), () => IncreaseSpellLevel(Spell.Quake),
                [KISHelper.ResourceTexture("inv_quake_01"), KISHelper.ResourceTexture("inv_quake_02")], false, 7);
            AppendCustomImageTitleByName(LangKey.DEBUG_GREAT_SLASH_NAME.InGameKey(),
                                            () => pd.GetBool(nameof(pd.hasDashSlash)),
                                            () => ToggleNailArt(NailArt.GREAT_SLASH),
                                            "inv_upgraded_slash", false, 7);
            AppendCustomImageTitleByName(LangKey.DEBUG_DASH_SLASH_NAME.InGameKey(),
                                            () => pd.GetBool(nameof(pd.hasUpwardSlash)),
                                            () => ToggleNailArt(NailArt.DASH_SLASH),
                                            "inv_dash_slash", false, 7);
            AppendCustomImageTitleByName(LangKey.DEBUG_CYCLONE_NAME.InGameKey(),
                                            () => pd.GetBool(nameof(pd.hasCyclone)),
                                            () => ToggleNailArt(NailArt.CYCLONE),
                                            "inv_cyclone", false, 7);
            __instance.AppendSectionHeader(LangKey.DEBUG_CHARM.InGameKey());
            __instance.AppendRow(1, 1);
            __instance.AppendBasicControl(LangKey.DEBUG_ALL_CHARMS.InGameKey(),
                                            GiveAllCharms);
            __instance.AppendBasicControl(LangKey.DEBUG_REMOVE_ALL_CHARMS.InGameKey(),
                RemoveAllCharms);
            __instance.AppendRow(1);
            __instance.AppendNumericControl(LangKey.CHARMSLOT_NAME.InGameKey(),
                                            () => pd.charmSlots,
                                            3,
                                            (val) => pd.SetInt(nameof(pd.charmSlots), (int)val),
                                            IncreaseCharmSlots,
                                            DecreaseCharmSlots,
                                            () => pd.SetInt(nameof(pd.charmSlots), 3));
            __instance.AppendRow(1);
            __instance.AppendBasicControl(LangKey.DEBUG_FIX_CHARMSLOTS.InGameKey(), FixCharmSlots);
            //The assignment of `KnightInSilksong.Instance.charm` is earlier than here so it's OK.
            CharmIconList charmIconList = KnightInSilksong.Instance.charm.FindGameObjectInChildren("Charm Icons").GetComponent<CharmIconList>();
            for (int i = 1; i <= 40; i++)
            {
                if (i % 6 == 1) __instance.AppendTileRow(6);
                Charm charm = (Charm)i;
                if (charm.IsFragileCharm())
                {
                    string name = charm.ToString().Replace("Unbreakable", "").ToLower();
                    AppendLeveledTile(charm.InGameKey(),
                                                () => GetFragileState(charm),
                                                () => CycleCharm(charm),
                                                [KISHelper.ResourceTexture("charm_glass_"+name), KISHelper.ResourceTexture("charm_broken_"+name),
                                                    KISHelper.ResourceTexture("charm_full_"+name)], false, 6);
                    continue;
                }
                switch (charm)
                {
                    case Charm.Grimmchild:
                        AppendLeveledTile(LangKey.GRIMM_CHILD.InGameKey(),
                                                () => !pd.gotCharm_40 ? 0 : pd.grimmChildLevel,
                                                () => CycleCharm(charm),
                                                [KISHelper.ResourceTexture("charm_grimmkin_01"),
                                                KISHelper.ResourceTexture("charm_grimmkin_02"),
                                                KISHelper.ResourceTexture("charm_grimmkin_03"),
                                                KISHelper.ResourceTexture("charm_grimmkin_04"),
                                                KISHelper.ResourceTexture("charm_grimmkin_05")], false, 6);
                        break;
                    case Charm.VoidHeart:
                        AppendLeveledTile(LangKey.KING_SOUL.InGameKey(),
                                                () => !pd.gotCharm_36 ? 0 : pd.royalCharmState,
                                                () => CycleCharm(Charm.VoidHeart),
                                                [KISHelper.ResourceTexture("charm_white_left"), KISHelper.ResourceTexture("charm_white_right"),
                                                    KISHelper.ResourceTexture("charm_white_full"), KISHelper.ResourceTexture("charm_black")], false, 6);
                        break;
                    default:
                        AppendCustomImageTitleWithSprite(charm.InGameKey(),
                                                            () => pd.GetBool("gotCharm_" + (int)charm),
                                                            () => CycleCharm(charm),
                                                            charmIconList.GetSprite(i), false, 6);
                        break;
                }
            }
            var text = __instance.AppendSectionHeader(LangKey.DEBUG_PROMPT.InGameKey());
            text.FontSize = MainPanel.KeybindHeaderFontSize;

        }
        private static void RegisterBindableFunctions()
        {
            DebugMod.DebugMod.AddActionToKeyBindList(GiveAllSkills, LangKey.DEBUG_ALL_SKILL.InGameKey(), LangKey.DEBUG_KNIGHT.InGameKey());
            DebugMod.DebugMod.AddActionToKeyBindList(GiveAllCharms, LangKey.DEBUG_ALL_CHARMS.InGameKey(), LangKey.DEBUG_KNIGHT.InGameKey());
            DebugMod.DebugMod.AddActionToKeyBindList(RemoveAllCharms, LangKey.DEBUG_REMOVE_ALL_CHARMS.InGameKey(), LangKey.DEBUG_KNIGHT.InGameKey());
            DebugMod.DebugMod.AddActionToKeyBindList(IncreaseCharmSlots, LangKey.DEBUG_INCREASE_CHARMSLOTS.InGameKey(), LangKey.DEBUG_KNIGHT.InGameKey());
            DebugMod.DebugMod.AddActionToKeyBindList(DecreaseCharmSlots, LangKey.DEBUG_DECREASE_CHARMSLOTS.InGameKey(), LangKey.DEBUG_KNIGHT.InGameKey());
            DebugMod.DebugMod.AddActionToKeyBindList(FixCharmSlots, LangKey.DEBUG_FIX_CHARMSLOTS.InGameKey(), LangKey.DEBUG_KNIGHT.InGameKey());
            DebugMod.DebugMod.AddActionToKeyBindList(KnightInSilksong.Instance.ToggleKnight, LangKey.SWITCH_CHARACTER.InGameKey(), LangKey.DEBUG_KNIGHT.InGameKey());
        }
        private static void UpdateCharmsEffects()
        {
            pd.CalculateNotchesUsed();
            if (!KnightInSilksong.IsKnight) return;

            PlayMakerFSM.BroadcastEvent("CHARM INDICATOR CHECK");
            PlayMakerFSM.BroadcastEvent("CHARM EQUIP CHECK");

            IEnumerator SpawnGrimmChild()
            {
                for (int i = 0; i < 2; i++) yield return null;
                if (!KnightInSilksong.IsKnight || hc == null) yield break;
                hc.transform.Find("Charm Effects")?.gameObject.LocateMyFSM("Spawn Grimmchild")?.SendEvent("CHARM EQUIP CHECK");
            }

            if (ObjectPool.instance && KnightInSilksong.loaded_gos.TryGetValue("Grimmchild", out var grimmPrefab) && grimmPrefab)
            {
                ObjectPool.RecycleAll(grimmPrefab);
            }
            if (pd.equippedCharm_40) // Grimmchild
            {
                GameManager.instance.StartCoroutine(SpawnGrimmChild());
            }
        }

        public static void ToggleNailArt(NailArt nailArt)
        {
            var name = nailArt.PdGotField();
            pd.SetBool(name, !pd.GetBool(name));
            pd.SetBool(nameof(pd.hasNailArt), pd.GetBool(nameof(pd.hasDashSlash)) || pd.GetBool(nameof(pd.hasUpwardSlash)) || pd.GetBool(nameof(pd.hasCyclone)));
            pd.SetBool(nameof(pd.hasAllNailArts), pd.GetBool(nameof(pd.hasDashSlash)) && pd.GetBool(nameof(pd.hasUpwardSlash)) && pd.GetBool(nameof(pd.hasCyclone)));
        }
        public static void ToggleAcidSwim()
        {
            var prior = pd.GetBool(nameof(pd.hasAcidArmour));
            pd.SetBool(nameof(pd.hasAcidArmour), !prior);
            if (!prior) PlayMakerFSM.BroadcastEvent("GET ACID ARMOUR");
        }
        public static void ToggleSuperDash()
        {
            var prior = pd.GetBool(nameof(pd.hasSuperDash));
            pd.SetBool(nameof(pd.hasSuperDash), !prior);
            pd.SetBool(nameof(pd.canSuperDash), !prior);
        }
        public static void ToggleDreamGate() // TODO: should dreamgate be rolled into Dream Nail level?
        {
            if (!pd.GetBool(nameof(pd.hasDreamGate)))
            {
                if (!pd.GetBool(nameof(pd.hasDreamNail))) pd.SetBool(nameof(pd.hasDreamNail), true);
                pd.SetBool(nameof(pd.hasDreamGate), true);
                hc?.gameObject.LocateMyFSM("Dream Nail").FsmVariables.FindFsmBool("Dream Warp Allowed").Value = true;
            }
            else
            {
                pd.SetBool(nameof(pd.hasDreamGate), false);
                hc?.gameObject.LocateMyFSM("Dream Nail").FsmVariables.FindFsmBool("Dream Warp Allowed").Value = false;
            }
        }
        public static int GetDreamNailLevel()
        {
            if (pd.GetBool(nameof(pd.hasDreamNail)) && pd.GetBool(nameof(pd.dreamNailUpgraded))) return 2;
            if (pd.GetBool(nameof(pd.hasDreamNail))) return 1;
            return 0;
        }
        public static void CycleDreamNail()
        {
            var nextState = (GetDreamNailLevel() + 1) % 3; // range 0-2
            pd.SetBool(nameof(pd.hasDreamNail), nextState > 0);
            pd.SetBool(nameof(pd.dreamNailUpgraded), nextState == 2);
        }
        public static void ToggleDoubleJump()
        {
            pd.SetBool(nameof(pd.hasDoubleJump), !pd.GetBool(nameof(pd.hasDoubleJump)));
        }
        public static void ToggleWallJump()
        {
            //Due to the existence of one-time walljump, the logic of `GetBool("hasWalljump")` is specially processed, so we directly obtain its value
            var prior = pd.hasWalljump;
            pd.SetBool(nameof(pd.hasWalljump), !prior);
            pd.SetBool(nameof(pd.canWallJump), !prior);
        }
        public static int GetDashLevel()
        {
            return !pd.GetBool(nameof(pd.hasDash)) ? 0 :
                pd.GetBool(nameof(pd.hasShadowDash)) ? 2 : 1;
        }
        public static void CycleDash()
        {
            var nextLevel = (GetDashLevel() + 1) % 3; // range 0-2
            pd.SetBool(nameof(pd.hasDash), nextLevel > 0);
            pd.SetBool(nameof(pd.canDash), nextLevel > 0);
            pd.SetBool(nameof(pd.hasShadowDash), nextLevel == 2);
            pd.SetBool(nameof(pd.canShadowDash), nextLevel == 2);
            if (nextLevel == 2) EventRegister.SendEvent("GOT SHADOW DASH");
        }
        public static void GiveAllSkills()
        {
            pd?.screamLevel = 2;
            pd?.fireballLevel = 2;
            pd?.quakeLevel = 2;

            pd?.hasDash = true;
            pd?.canDash = true;
            pd?.hasShadowDash = true;
            pd?.canShadowDash = true;
            pd?.hasWalljump = true;
            pd?.canWallJump = true;
            pd?.hasDoubleJump = true;
            pd?.hasSuperDash = true;
            pd?.canSuperDash = true;
            pd?.hasAcidArmour = true;

            pd?.hasDreamNail = true;
            pd?.dreamNailUpgraded = true;
            pd?.hasDreamGate = true;

            pd?.hasNailArt = true;
            pd?.hasCyclone = true;
            pd?.hasDashSlash = true;
            pd?.hasUpwardSlash = true;
            pd?.hasAllNailArts = true;
        }
        public static void IncreaseCharmSlots()
        {
            pd.IncrementInt(nameof(pd.charmSlots));
        }
        public static void DecreaseCharmSlots()
        {
            pd.DecrementInt(nameof(pd.charmSlots));
        }
        public static void GiveAllCharms()
        {
            for (int i = 1; i <= 40; i++)
            {
                pd.SetBool("gotCharm_" + i, true);
            }
            pd.SetInt(nameof(pd.charmSlots), 10);
            pd.SetBool(nameof(pd.hasCharm), true);
            pd.SetInt(nameof(pd.charmsOwned), 40);
            pd.SetInt(nameof(pd.royalCharmState), 4);
            pd.SetBool(nameof(pd.gotShadeCharm), true);
            pd.SetInt(nameof(pd.charmCost_36), 0);
            pd.SetBool(nameof(pd.fragileGreed_unbreakable), true);
            pd.SetBool(nameof(pd.fragileStrength_unbreakable), true);
            pd.SetBool(nameof(pd.fragileHealth_unbreakable), true);
            pd.SetInt(nameof(pd.grimmChildLevel), 5);
            pd.SetInt(nameof(pd.charmCost_40), 3);
            pd.SetInt(nameof(pd.charmSlots), 11);
            UpdateCharmsEffects();
        }
        public static void RemoveAllCharms()
        {
            for (int i = 1; i <= 40; i++)
            {
                pd.SetBool("gotCharm_" + i, false);
                pd.SetBool("equippedCharm_" + i, false);
            }

            pd.SetInt(nameof(pd.charmSlots), 3);
            pd.SetBool(nameof(pd.hasCharm), false);
            pd.SetInt(nameof(pd.charmsOwned), 0);
            pd.SetInt(nameof(pd.royalCharmState), 0);
            pd.SetBool(nameof(pd.gotShadeCharm), false);
            pd.SetBool(nameof(pd.fragileGreed_unbreakable), true);
            pd.SetBool(nameof(pd.fragileStrength_unbreakable), true);
            pd.SetBool(nameof(pd.fragileHealth_unbreakable), true);
            pd.SetInt(nameof(pd.grimmChildLevel), 0);
            pd.SetInt(nameof(pd.charmCost_40), 2);
            pd.SetInt(nameof(pd.charmSlots), 3);
            pd.equippedCharms.Clear();
            pd.SetInt(nameof(pd.charmSlotsFilled), 0);
            UpdateCharmsEffects();
        }
        public static void FixCharmSlots()
        {
            pd.CalculateNotchesUsed();
        }

        public static void CycleCharm(int charmId) => CycleCharm((Charm)charmId);
        public static void CycleCharm(Charm charm)
        {
            var charmId = (int)charm;
            var hasCharm = pd.GetBool($"gotCharm_{charmId}");

            switch (charmId)
            {
                case 40: // Grimmchild
                    var newChildLevel = (pd.grimmChildLevel + 1) % 6; // Range 0-5
                    pd.SetBool(nameof(pd.gotCharm_40), newChildLevel > 0);
                    if (newChildLevel == 0) RemoveCharm(charmId);
                    pd.SetInt(nameof(pd.charmCost_40), newChildLevel == 5 ? 3 : 2);
                    pd.SetInt(nameof(pd.grimmChildLevel), newChildLevel);
                    pd.SetBool(nameof(pd.destroyedNightmareLantern), newChildLevel == 5);
                    break;
                case 36: // Kingsoul
                    var newKsLevel = (pd.royalCharmState + 1) % 5; // Range 0-4
                    pd.gotCharm_36 = newKsLevel > 0;
                    if (newKsLevel == 0) RemoveCharm(charmId);
                    pd.royalCharmState = newKsLevel;
                    pd.charmCost_36 = newKsLevel switch
                    {
                        3 => 5,
                        4 => 0,
                        _ => pd.charmCost_36
                    };
                    break;
                case 23:
                case 24:
                case 25: // Fragile charms
                    var nextState = (GetFragileState(charm) + 1) % 4;  // range 0-3
                    pd.SetBool(charm.PdGotField(), nextState != 0);
                    if (nextState == 0) RemoveCharm(charmId);
                    pd.SetBool(charm.PdUnbreakableField(), nextState == 3);
                    pd.SetBool(charm.PdBrokenField(), nextState == 2);
                    break;
                default:
                    pd.SetBool($"gotCharm_{charmId}", !hasCharm);
                    if (hasCharm) RemoveCharm(charmId);
                    break;
            }
            UpdateCharmsEffects();
        }

        public static void RemoveCharm(int id)
        {
            pd.SetBool($"equippedCharm_{id}", false);
            pd.equippedCharms.Remove(id);
            pd.CalculateNotchesUsed();
        }

        public static int GetFragileState(Charm charm)
        {
            if (!pd.GetBool(charm.PdGotField())) return 0; // unobtained
            if (pd.GetBool(charm.PdUnbreakableField())) return 3; // unbreakable
            return pd.GetBool(charm.PdBrokenField()) ? 2 : 1; // broken / unbroken
        }
        public static void IncreaseSpellLevel(Spell spell)
        {
            var name = spell switch
            {
                Spell.Fireball => nameof(pd.fireballLevel),
                Spell.Quake => nameof(pd.quakeLevel),
                Spell.Scream => nameof(pd.screamLevel),
                _ => throw new ArgumentOutOfRangeException(nameof(spell), spell, "Not a valid spell")
            };
            pd.SetInt(name, (pd.GetInt(name) + 1) % 3); // range 0-2
        }
        #endregion
    }
}
