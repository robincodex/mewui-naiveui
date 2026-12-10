using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Specialized <see cref="StackPanel"/> that preserves linear layout order while rendering hovered,
/// active/focused, and validation-flagged siblings last so shared <c>-1px</c> inner borders and focus
/// halos are never occluded by subsequent neighbors.
/// </summary>
/// <remarks>
/// Overriding <see cref="RenderSubtree"/> without overriding MewUI's internal composition declaration
/// causes the retained scene graph to record this panel as a unified compatibility subtree whose
/// <c>SubtreeContentVersion</c> invalidates cleanly whenever any member state changes.
/// </remarks>
internal sealed class NaiveGroupElevationStackPanel : StackPanel
{
    /// <summary>
    /// Baseline Z-elevation tier for static labels and resting, disabled, or loading controls.
    /// </summary>
    internal const int BaseTier = 0;

    /// <summary>
    /// Elevated Z-tier for enabled inputs displaying <see cref="NaiveStatus.Warning"/> or <see cref="NaiveStatus.Error"/> borders.
    /// </summary>
    internal const int StatusTier = 1;

    /// <summary>
    /// Elevated Z-tier for enabled controls under the pointer (<see cref="UIElement.IsMouseOver"/>).
    /// </summary>
    internal const int HoverTier = 2;

    /// <summary>
    /// Highest Z-elevation tier for focused controls, pressed buttons, or active button click waves.
    /// </summary>
    internal const int ActiveTier = 3;

    /// <summary>
    /// Determines the Z-elevation paint tier for a child element inside a joined input or button group.
    /// </summary>
    /// <param name="child">
    /// Candidate group member element.
    /// </param>
    /// <returns>
    /// One of <see cref="BaseTier"/>, <see cref="StatusTier"/>, <see cref="HoverTier"/>, or <see cref="ActiveTier"/>.
    /// </returns>
    internal static int GetElevationTier(Element child)
    {
        ArgumentNullException.ThrowIfNull(child);

        if (child is not UIElement ui || !ui.IsVisible || !ui.IsEffectivelyEnabled)
        {
            return BaseTier;
        }

        // Static addon labels never paint hover or focus borders and must not cover active siblings.
        if (child is NaiveInputGroupLabel)
        {
            return BaseTier;
        }

        if (
            ui.IsFocused
            || ui.IsFocusWithin
            || (child is NaiveInput input && input.IsInputFocused)
            || (child is NaiveInputNumber number && number.IsInputFocused)
            || (child is NaiveSelect select && select.IsOpen)
            || (child is NaiveTreeSelect treeSelect && treeSelect.IsOpen)
            || (child is NaiveButton button && button.IsGroupElevatedActive)
        )
        {
            return ActiveTier;
        }

        if (ui.IsMouseOver && child is not NaiveButton { IsLoading: true })
        {
            return HoverTier;
        }

        if (
            child is NaiveInput { Status: NaiveStatus.Warning or NaiveStatus.Error }
            || child is NaiveInputNumber { HasElevatedValidationStatus: true }
            || child is NaiveSelect { Status: NaiveStatus.Warning or NaiveStatus.Error }
            || child is NaiveTreeSelect { Status: NaiveStatus.Warning or NaiveStatus.Error }
        )
        {
            return StatusTier;
        }

        return BaseTier;
    }

    /// <summary>
    /// Computes the deterministic child render index permutation sorted stably by ascending
    /// <see cref="GetElevationTier"/>.
    /// </summary>
    /// <param name="children">
    /// Ordered child collection in layout order.
    /// </param>
    /// <returns>
    /// Indices into <paramref name="children"/> in the exact order they will render.
    /// </returns>
    internal static int[] ComputeRenderOrder(IReadOnlyList<Element> children)
    {
        ArgumentNullException.ThrowIfNull(children);

        int count = children.Count;
        if (count == 0)
        {
            return [];
        }

        int[] order = new int[count];
        int writeIndex = 0;

        for (int tier = BaseTier; tier <= ActiveTier; tier++)
        {
            for (int i = 0; i < count; i++)
            {
                if (GetElevationTier(children[i]) == tier)
                {
                    order[writeIndex++] = i;
                }
            }
        }

        return order;
    }

    /// <summary>
    /// Renders visible children in ascending Z-elevation tier order with zero per-frame heap allocations.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void RenderSubtree(IGraphicsContext context)
    {
        IReadOnlyList<Element> children = ChildrenList;
        int count = children.Count;
        if (count == 0)
        {
            return;
        }

        if (ClipToBounds)
        {
            context.Save();
            context.SetClip(Bounds);
            try
            {
                RenderChildrenElevated(context, children, count);
            }
            finally
            {
                context.Restore();
            }
        }
        else
        {
            RenderChildrenElevated(context, children, count);
        }
    }

    /// <summary>
    /// Executes fast linear rendering when all children share <see cref="BaseTier"/>, or multi-tier
    /// elevated rendering when any child is hovered, active/focused, or validation-flagged.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="children">
    /// Panel child list in layout order.
    /// </param>
    /// <param name="count">
    /// Number of child elements in <paramref name="children"/>.
    /// </param>
    private static void RenderChildrenElevated(
        IGraphicsContext context,
        IReadOnlyList<Element> children,
        int count
    )
    {
        int maxTier = BaseTier;
        for (int i = 0; i < count; i++)
        {
            Element child = children[i];
            if (!IsChildVisible(child))
            {
                continue;
            }

            int tier = GetElevationTier(child);
            if (tier > maxTier)
            {
                maxTier = tier;
            }
        }

        if (maxTier == BaseTier)
        {
            for (int i = 0; i < count; i++)
            {
                Element child = children[i];
                if (IsChildVisible(child))
                {
                    child.Render(context);
                }
            }

            return;
        }

        for (int tier = BaseTier; tier <= maxTier; tier++)
        {
            for (int i = 0; i < count; i++)
            {
                Element child = children[i];
                if (IsChildVisible(child) && GetElevationTier(child) == tier)
                {
                    child.Render(context);
                }
            }
        }
    }

    /// <summary>
    /// Checks whether a panel child is visible, treating non-<see cref="UIElement"/> instances as visible.
    /// </summary>
    /// <param name="child">
    /// Child element to inspect.
    /// </param>
    /// <returns>
    /// <c>true</c> if the child should participate in rendering; otherwise <c>false</c>.
    /// </returns>
    private static bool IsChildVisible(Element child) => child is not UIElement ui || ui.IsVisible;
}
