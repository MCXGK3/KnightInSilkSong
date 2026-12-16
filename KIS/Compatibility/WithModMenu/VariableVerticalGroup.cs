using System.Diagnostics.CodeAnalysis;
using Silksong.ModMenu;
using Silksong.ModMenu.Elements;
using Silksong.ModMenu.Internal;
using UnityEngine.UI;

namespace KIS.Compatibility;

public class VariableVerticalGroup : AbstractGroup
{
    public readonly List<(IMenuEntity Entity, Func<IMenuEntity, float> GetHeight, Func<IMenuEntity, float> TopPadding)> entitiesWithHeight = new();
    public readonly List<IMenuEntity> entities = new();
    public bool HideInactiveElements = true;

    private ScrollingPane ownerPane;
    private bool enableViewportCulling;
    private float cullBuffer;
    private Func<IMenuEntity, bool> keepActivePredicate;
    private readonly List<(IMenuEntity Entity, float TopY, float BottomY)> layoutBounds = new();

    public ScrollingPane CreateScrollingPane(
        float height = 906f,
        float width = 2000f,
        Color? backgroundColor = null,
        bool cullOffscreen = false,
        float cullBuffer = 180f,
        Func<IMenuEntity, bool> keepActivePredicate = null)
    {
        ScrollingPane pane = new(this)
        {
            ViewportSize = new Vector2(width, height),
            Axes = ScrollingPane.ScrollAxes.Vertical
        };
        if (backgroundColor.HasValue)
        {
            var bg = pane.scrollPane.GetComponent<Image>() ?? pane.scrollPane.AddComponent<Image>();
            bg.color = backgroundColor.Value;
            bg.raycastTarget = false;
        }

        ownerPane = pane;
        enableViewportCulling = cullOffscreen;
        this.cullBuffer = cullBuffer;
        this.keepActivePredicate = keepActivePredicate;
        if (cullOffscreen)
        {
            pane.scrollRect.onValueChanged.AddListener(_ => UpdateViewportCulling());
        }
        return pane;
    }

    public void NotifyContentChanged()
    {
        ownerPane?.QueueContentResize();
    }

    public void UpdateViewportCulling()
    {
        if (!enableViewportCulling || ownerPane == null || layoutBounds.Count <= 2)
        {
            return;
        }

        if (!ownerPane.scrollPane.activeInHierarchy)
        {
            return;
        }

        var viewport = ownerPane.scrollRect.viewport;
        var contentRect = ownerPane.contentPane.transform as RectTransform;
        if (viewport == null || contentRect == null || viewport.rect.height <= 1f || contentRect.rect.height <= 1f)
        {
            return;
        }

        Vector3 worldMin = viewport.TransformPoint(new Vector3(0f, viewport.rect.yMin, 0f));
        Vector3 worldMax = viewport.TransformPoint(new Vector3(0f, viewport.rect.yMax, 0f));
        // MenuElement anchoredPosition is relative to contentRect's center, while InverseTransformPoint is relative to its pivot.
        float centerOffsetY = contentRect.rect.center.y;
        float visibleMinY = contentRect.InverseTransformPoint(worldMin).y - centerOffsetY - cullBuffer;
        float visibleMaxY = contentRect.InverseTransformPoint(worldMax).y - centerOffsetY + cullBuffer;

        int lastIndex = layoutBounds.Count - 1;
        for (int i = 0; i <= lastIndex; i++)
        {
            var (entity, topY, bottomY) = layoutBounds[i];
            // Keep first & last rows active so ScrollingPane.CalculateContentBounds always measures full height.
            bool shouldBeActive = i == 0
                || i == lastIndex
                || (topY >= visibleMinY && bottomY <= visibleMaxY)
                || (keepActivePredicate != null && keepActivePredicate(entity));

            SetEntityActive(entity, shouldBeActive);
        }
    }

    private static void SetEntityActive(IMenuEntity entity, bool active)
    {
        foreach (var element in entity.AllElements())
        {
            var container = element.Container;
            if (container == null) continue;
            bool target = active && element.Visibility.VisibleSelf;
            if (container.activeSelf != target)
            {
                container.SetActive(target);
            }
        }
    }

    public override IEnumerable<IMenuEntity> AllEntities()
    {
        return entities;
    }

    public IEnumerable<IMenuEntity> NonHiddenEntities()
    {
        if (!HideInactiveElements)
        {
            return entities;
        }
        return entities.Where(e => IMenuEntityExtensions.get_VisibleSelf(e));
    }

    public override IEnumerable<INavigable> GetNavigables(NavigationDirection direction)
    {
        return direction switch
        {
            NavigationDirection.Left or NavigationDirection.Right => NonHiddenEntities().OfType<INavigable>(),
            NavigationDirection.Up => NonHiddenEntities().OfType<INavigable>().Take(1),
            NavigationDirection.Down => NonHiddenEntities().OfType<INavigable>().Reverse().Take(1),
            _ => throw direction.UnsupportedEnum()
        };
    }

    public override bool GetSelectable(NavigationDirection direction, [MaybeNullWhen(false)] out Selectable selectable)
    {
        switch (direction)
        {
            case NavigationDirection.Left:
            case NavigationDirection.Right:
                selectable = (from n in NonHiddenEntities().MedianOutwards().OfType<INavigable>()
                              select n.GetSelectable(direction, out Selectable s) ? s : null).FirstOrDefault();
                return selectable != null;
            case NavigationDirection.Up:
                selectable = (from n in NonHiddenEntities().OfType<INavigable>()
                              select n.GetSelectable(direction, out Selectable s) ? s : null).LastOrDefault();
                return selectable != null;
            case NavigationDirection.Down:
                selectable = (from n in NonHiddenEntities().OfType<INavigable>()
                              select n.GetSelectable(direction, out Selectable s) ? s : null).FirstOrDefault();
                return selectable != null;
            default:
                throw direction.UnsupportedEnum();
        }
    }

    public override void UpdateLayout(Vector2 localAnchorPos)
    {
        ClearNeighbors();
        layoutBounds.Clear();

        Vector2 pos = localAnchorPos;
        foreach (var (entity, getHeight, topPadding) in entitiesWithHeight)
        {
            if (HideInactiveElements && !IMenuEntityExtensions.get_VisibleSelf(entity))
            {
                continue;
            }

            float topY = pos.y;
            float itemHeight = getHeight(entity);
            if (topPadding != null)
            {
                float pad = topPadding(entity);
                pos.y -= pad;
                entity.UpdateLayout(pos);
                pos.y -= itemHeight - pad;
            }
            else
            {
                pos.y -= itemHeight / 2f;
                entity.UpdateLayout(pos);
                pos.y -= itemHeight / 2f;
            }

            layoutBounds.Add((entity, topY, pos.y));
        }

        foreach (var (upper, lower) in NonHiddenEntities().OfType<INavigable>().Pairs())
        {
            upper.ConnectSymmetric(lower, NavigationDirection.Down);
        }

        if (enableViewportCulling && localAnchorPos != Vector2.zero)
        {
            UpdateViewportCulling();
        }
    }

    public void Add(IMenuEntity entity, Func<IMenuEntity, float> heightFunc = null, Func<IMenuEntity, float> topPadding = null)
    {
        entities.Add(entity);
        entitiesWithHeight.Add((entity, heightFunc ?? (_ => SpacingConstants.VSPACE_MEDIUM), topPadding));
        AddChild(entity);
        NotifyContentChanged();
    }

    public void Insert(int index, IMenuEntity entity, Func<IMenuEntity, float> heightFunc = null, Func<IMenuEntity, float> topPadding = null)
    {
        entities.Insert(index, entity);
        entitiesWithHeight.Insert(index, (entity, heightFunc ?? (_ => SpacingConstants.VSPACE_MEDIUM), topPadding));
        AddChild(entity);
        NotifyContentChanged();
    }

    public override bool Contains(IMenuEntity entity)
    {
        return entities.Contains(entity);
    }

    public bool Remove(IMenuEntity entity)
    {
        int index = entities.IndexOf(entity);
        if (index == -1)
        {
            return false;
        }

        entities.RemoveAt(index);
        entitiesWithHeight.RemoveAt(index);
        entity.ClearParents();
        NotifyContentChanged();
        return true;
    }

    public override void Clear()
    {
        foreach (var entity in entities)
        {
            entity.ClearParents();
        }
        entities.Clear();
        entitiesWithHeight.Clear();
        layoutBounds.Clear();
        NotifyContentChanged();
    }
}
