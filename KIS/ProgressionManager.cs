using HutongGames.PlayMaker.Actions;
using KIS.Utils;
using UnityEngine.SceneManagement;
using PDA = PrepatcherPlugin.PlayerDataAccess;

namespace KIS;

public class ProgressionManager
{
    private static GameObject smallPlatform;

    private static int oldKnightHealth = 0;
    private static int oldKnightMPCharge = 0;
    private static int knightSoulRemainder = 0;

    private static bool managedFsmChange = false;

    private static SyncManager syncManager = new();

    private static Dictionary<string, List<Vector2>> platform_positions = new()
    {
        {"under_17", [
            new(45f, 15f)
        ]},
        {"bone_east_20",[
            new(113f,19f)
        ]},
        {"under_18",[
            new(117f,14f),
            new(40f,33.5f),
            new(79f,34f)
        ]},
        {
            "hang_13",[
                new(53f,17.5f)
            ]},
        {
            "peak_01",[
                // From the Slab, on both sides of the rings
                new(30.56f, 66.5f), new(77f, 68.55f),
                // Lower shaft
                new(23.5f, 92.1f), new(27.6f, 104.4f), new(16.9f, 121.1f),
                new(20.5f, 125.8f), new(23.4f, 158.7f),
                // Spiked wall and upper rings
                new(29.8f, 183.1f), new(38.9f, 188f), new(43.4f, 193.15f),
                new(47.3f, 210.4f), new(56.2f, 215f), new(59.7f, 219.8f),
                new(62.7f, 224.3f), new(58.8f, 228.9f),
                // Above the shelter
                new(35.2f, 251.7f), new(30.4f, 256.2f),
                // Final ascent towards Peak_07
                new(29f, 263f), new(33.7f, 267.6f), new(39f, 272.2f),
                new(48.3f, 276.5f), new(53f, 281.1f), new(48f, 285.7f),
                new(52.8f, 290.2f), new(48.7f, 294.6f)
            ]
        },
        {
            "peak_02",[
                // Between the eastern exits
                new(41.5f, 11.1f), new(46.5f, 15.65f), new(41.55f, 20.1f)
            ]
        },
        {
            "peak_07",[
                // Lower shaft
                new(37f, 6.9f), new(41.9f, 11.4f), new(46.9f, 16.1f),
                new(42.1f, 20.6f), new(36.9f, 25.3f), new(40.4f, 29.8f),
                new(49.7f, 34.3f), new(54.9f, 38.7f),
                // Eastern switchbacks
                new(64.4f, 41.7f), new(69.1f, 46.1f), new(73.2f, 50.6f),
                new(82.6f, 54.7f), new(87.4f, 59.3f), new(82.7f, 63.8f),
                new(87.5f, 68.4f), new(82.7f, 73f),
                // Westbound crossing
                new(58.8f, 81.1f), new(49.6f, 85.4f),
                // Upper shaft
                new(28.8f, 91.1f), new(23.8f, 95.7f), new(18.9f, 100.2f),
                new(21.5f, 109.1f), new(22.1f, 121.1f), new(27.2f, 125.7f),
                new(31.8f, 130.2f), new(41.2f, 134.5f), new(50.7f, 138.9f)
            ]
        }
    };

    private static bool subscribed;
    private static bool loadingPlatform;
    private static GameObject platforms;

    public static void setup()
    {
        if (subscribed) return;
        subscribed = true;
        SceneManager.activeSceneChanged += onActiveSceneChanged;
        KnightInSilksong.Instance.OnToggleKnight += ShowPlatforms;
        KnightGameplayOptions.AssistPlatforms.SettingChanged += OnPlatformsChanged;
        PlacePlatforms(SceneManager.GetActiveScene());
    }

    private static async void setupPlatform()
    {
        loadingPlatform = true;
        try
        {
            smallPlatform = await SceneObjectManager.loadObjectFromScene("Tut_01b", "bone_plat_03 (2)");
            smallPlatform.SetActive(false);
            smallPlatform.name = "smallPlatform";
            // The first switch can happen after the room has already loaded.
            PlacePlatforms(SceneManager.GetActiveScene());
        }
        finally
        {
            loadingPlatform = false;
        }
    }

    private static void OnPlatformsChanged(object sender, EventArgs args) =>
        ShowPlatforms(KnightInSilksong.IsKnight);

    private static void ShowPlatforms(bool knight)
    {
        if (platforms)
            platforms.SetActive(knight && KnightGameplayOptions.AssistPlatforms.Value);
    }

    private static void PlacePlatforms(Scene scene)
    {
        if (platforms && platforms.scene == scene) return;
        if (platforms)
        {
            platforms.SetActive(false);
            Object.Destroy(platforms);
            platforms = null;
        }
        if (!platform_positions.TryGetValue(scene.name.ToLowerInvariant(), out var positions)) return;
        if (!smallPlatform)
        {
            if (!loadingPlatform) setupPlatform();
            return;
        }

        platforms = new GameObject("Knight Platforms");
        SceneManager.MoveGameObjectToScene(platforms, scene);
        ShowPlatforms(KnightInSilksong.IsKnight);
        foreach (var pos in positions)
        {
            var platform = Object.Instantiate(smallPlatform, platforms.transform);
            platform.transform.position = pos;
            platform.SetActive(true);
        }
    }

    // assumes one exists in the current scene
    private static void placeBounceBloom(float x, float y, string name)
    {
        Vector2 pos = new Vector2(x, y);

        GameObject firstBloom = GameObject.Find(name);
        GameObject plat = UnityEngine.Object.Instantiate(firstBloom);
        plat.GetComponent<Transform>().position = pos;
        plat.SetActive(true);
    }

    private static void onActiveSceneChanged(Scene from, Scene to)
    {
        string scene = to.name.ToLower();
        managedFsmChange = false;
        //special fix
        switch (scene)
        {
            case "tut_01":
                patchIntroCutscenes();
                disableWeaknessCutscene();
                break;
            case "tut_03":
                disableWeaknessCutscene();
                break;
            case "bonetown":
                PDA.churchKeeperIntro = true;
                disableWeaknessCutscene();
                break;
            case "library_10":
                movePsalmCylinderDown();
                break;
            case "hang_01":
                moveHang01RingDown();
                break;
            case "shellwood_03":
                placeBounceBloom(10f, 21.5f, "Shellwood Bounce Bloom");
                break;
            case "shellwood_13":
                if (!PDA.hasWalljump)
                {
                    AddNonSlider("Chunk 0 2");
                }
                break;
            case "song_tower_01":
                MoveDoorPosition();
                break;
        }
        PlacePlatforms(to);
    }

    private static void MoveDoorPosition()
    {
        var boss_scene = GameObject.Find("Boss Scene");
        var shmr = boss_scene.FindGameObjectInChildren("Silk Heart Memory Return");
        var door = shmr.FindGameObjectInChildren("door_cinematicEnd");
        door.transform.SetPositionY(100f);
    }

    private static void AddNonSlider(string goname)
    {
        GameObject go = GameObject.Find(goname);
        go.GetAddComponent<NonSlider>();
    }

    public static void setProgression()
    {

        // fixes
        if (SceneManager.GetActiveScene().name.ToLower() == "song_tower_01")
        {
            if (!managedFsmChange)
                managedFsmChange = bypassSilkHeartLace();
        }
        else if (SceneManager.GetActiveScene().name.ToLower() == "cradle_03")
        {
            if (!managedFsmChange)
                managedFsmChange = fixEndSequence();
        }
        else
            managedFsmChange = false;
    }

    private static bool bypassSilkHeartLace()
    {
        GameObject ob = GameObject.Find("Silk Heart");

        if (ob == null)
            return false;

        // only gets here once the silk heart is active
        GameObject gate = GameObject.Find("song_tower_right_gate");

        gate.GetComponent<Gate>().Open();


        return true;
    }

    private static bool fixEndSequence()
    {
        GameObject ob = GameObject.Find("Death Sequence");

        if (ob == null)
            return false;

        PlayMakerFSM fsm = ob.GetFsm("Control");

        if (fsm.ActiveStateName == "Final Bind")
        {
            // back to hornet
            if (KnightInSilksong.IsKnight)
                KnightInSilksong.Instance.QueueStorySwitch(false);

            return true;
        }

        return false;
    }

    private static void patchIntroCutscenes()
    {
        if (PDA.bindCutscenePlayed == true)
        {
            return;
        }
        PDA.bindCutscenePlayed = true;

        // put knight high up
        HeroController.instance.transform.position = new Vector2(50f, 30f);


        KnightInSilksong.Instance.QueueStorySwitch(true);
    }

    private static void disableWeaknessCutscene()
    {
        GameObject weaknessCutscene = GameObject.Find("Weakness Scene");
        weaknessCutscene.active = false;
    }

    private static void movePsalmCylinderDown()
    {
        GameObject pickup = GameObject.Find("Collectable Item Pickup - Melody");
        if (pickup == null)
            return;

        pickup.transform.localPosition = new Vector2(pickup.transform.position.x, 3.6264f);
    }

    private static void moveHang01RingDown()
    {
        GameObject ring = GameObject.Find("Harpoon Ring Citadel (1)");
        if (ring == null)
            return;

        ring.transform.localPosition = new Vector2(ring.transform.position.x, 18.3f);
    }
}
