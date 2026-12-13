using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using MewUI.NaiveUI.Controls;

namespace MewUI.NaiveUI.Gallery.Pages;

/// <summary>
/// Builds individual Gallery showcase pages for Feedback &amp; Overlay components
/// (Alert, Drawer, Message, Modal, Notification, Popconfirm, Popover, Progress, Result, and Spin).
/// </summary>
internal static class FeedbackPages
{
    /// <summary>
    /// Builds the dedicated <see cref="NaiveAlert"/> showcase page.
    /// </summary>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildAlert()
    {
        StackPanel page = GalleryHelpers.CreatePage(
            "Alert (NaiveAlert)",
            "Inline feedback banners calibrated for Light and Dark modes across semantic statuses and closable options."
        );

        StackPanel alertStack = GalleryHelpers.CreateVerticalStack(10.0);
        alertStack.Add(
            new NaiveAlert(
                "Default Alert",
                "Neutral container surface for general notices.",
                NaiveStatus.Default
            )
        );
        alertStack.Add(
            new NaiveAlert(
                "Info Alert",
                "Informational banner styled from Sketch light/dark tokens.",
                NaiveStatus.Info
            )
        );
        alertStack.Add(
            new NaiveAlert(
                "Success Alert",
                "Your changes have been synchronized.",
                NaiveStatus.Success
            ).Closable()
        );
        alertStack.Add(
            new NaiveAlert(
                "Warning Alert",
                "Review pending breaking changes before publishing.",
                NaiveStatus.Warning
            )
        );
        alertStack.Add(
            new NaiveAlert(
                "Error Alert",
                "Connection timed out. Please retry shortly.",
                NaiveStatus.Error
            ).Closable()
        );
        page.Add(new NaiveCard("Semantic & Closable Alerts").Body(alertStack));

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveDrawer"/> showcase page.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for spawning edge-docked drawers.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildDrawer(Window owner)
    {
        StackPanel page = GalleryHelpers.CreatePage(
            "Drawer (NaiveDrawer)",
            "Edge-docked sliding overlay panels with smooth VSync enter/leave transitions across all four edges."
        );

        WrapPanel drawerRow = GalleryHelpers.CreateWrapRow();
        foreach (NaiveDrawerPlacement placement in Enum.GetValues<NaiveDrawerPlacement>())
        {
            NaiveDrawerPlacement edge = placement;
            drawerRow.Add(
                GalleryHelpers.CreateActionButton(
                    $"Open {edge} Drawer",
                    NaiveButtonType.Primary,
                    secondary: edge != NaiveDrawerPlacement.Right,
                    () => OpenSampleDrawer(owner, edge)
                )
            );
        }

        page.Add(new NaiveCard("Placement (Right / Left / Top / Bottom)").Body(drawerRow));
        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveMessage"/> showcase page.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for spawning top-stacked toast messages.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildMessage(Window owner)
    {
        StackPanel page = GalleryHelpers.CreatePage(
            "Message (NaiveMessage)",
            "Lightweight top-stacked OverlayLayer toasts with zero-jitter VSync slide animations and auto-dismiss."
        );

        WrapPanel msgRow = GalleryHelpers.CreateWrapRow();
        msgRow.Add(
            new NaiveButton("Info")
                .Type(NaiveButtonType.Info)
                .Secondary()
                .Also(b =>
                    b.Click += () => NaiveMessage.Info(owner, "This is a NaiveUI info message.")
                )
        );
        msgRow.Add(
            new NaiveButton("Success")
                .Type(NaiveButtonType.Success)
                .Secondary()
                .Also(b =>
                    b.Click += () =>
                        NaiveMessage.Success(
                            owner,
                            "Operation completed successfully!",
                            closable: true
                        )
                )
        );
        msgRow.Add(
            new NaiveButton("Warning")
                .Type(NaiveButtonType.Warning)
                .Secondary()
                .Also(b =>
                    b.Click += () => NaiveMessage.Warning(owner, "Disk quota is almost full.")
                )
        );
        msgRow.Add(
            new NaiveButton("Error")
                .Type(NaiveButtonType.Error)
                .Secondary()
                .Also(b => b.Click += () => NaiveMessage.Error(owner, "Failed to reach server."))
        );
        msgRow.Add(
            new NaiveButton("Loading")
                .Dashed()
                .Also(b => b.Click += () => NaiveMessage.Loading(owner, "Syncing design tokens..."))
        );
        page.Add(new NaiveCard("Toast Types").Body(msgRow));

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveModal"/> showcase page.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for overlay and native OS modal dialogs.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildModal(Window owner)
    {
        StackPanel page = GalleryHelpers.CreatePage(
            "Modal (NaiveModal)",
            "Supports both in-window OverlayLayer modals and native OS Window.ShowDialogAsync modal dialogs."
        );

        WrapPanel modalRow = GalleryHelpers.CreateWrapRow();

        NaiveButton overlayModalBtn = new NaiveButton("Overlay Modal").Type(
            NaiveButtonType.Primary
        );
        overlayModalBtn.Click += async () =>
        {
            bool ok = await NaiveModal.ShowAsync(
                owner,
                new NaiveModalOptions
                {
                    Title = "NaiveUI Overlay Modal",
                    Message =
                        "Mounted directly into Window.OverlayLayer with a translucent mask scrim, click-outside dismissal, and Escape key handling.",
                    PositiveText = "Accept",
                    NegativeText = "Cancel",
                }
            );
            NaiveMessage.Info(owner, ok ? "Overlay modal accepted." : "Overlay modal cancelled.");
        };

        NaiveButton dangerDialogBtn = new NaiveButton("Danger Confirm")
            .Type(NaiveButtonType.Error)
            .Secondary();
        dangerDialogBtn.Click += async () =>
        {
            bool ok = await NaiveModal.ConfirmAsync(
                owner,
                "Delete Workspace?",
                "This action cannot be undone. All local snapshots will be cleared.",
                NaiveStatus.Error,
                "Delete",
                "Keep"
            );
            if (ok)
            {
                NaiveMessage.Error(owner, "Confirmed destructive action.");
            }
            else
            {
                NaiveMessage.Success(owner, "Action safely cancelled.");
            }
        };

        NaiveButton nativeDialogBtn = new NaiveButton("Native OS Dialog Window").Dashed();
        nativeDialogBtn.Click += async () =>
        {
            bool ok = await NaiveModal.ConfirmAsync(
                owner,
                "Native ShowDialogAsync Mode",
                "This modal uses MewUI's native OS Window.ShowDialogAsync with NaiveUI styling applied.",
                NaiveStatus.Info,
                "OK",
                "Cancel",
                NaiveModalMode.DialogWindow
            );
            NaiveMessage.Info(owner, ok ? "Native dialog confirmed." : "Native dialog cancelled.");
        };

        modalRow.Add(overlayModalBtn);
        modalRow.Add(dangerDialogBtn);
        modalRow.Add(nativeDialogBtn);
        page.Add(new NaiveCard("Overlay Modal, Danger Confirm & Native Dialog").Body(modalRow));

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveNotification"/> showcase page.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for spawning corner-stacked notification cards.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildNotification(Window owner)
    {
        StackPanel page = GalleryHelpers.CreatePage(
            "Notification (NaiveNotification)",
            "Rich corner-stacked notifications with semantic icons, metadata timestamps, and auto or manual dismissal."
        );

        WrapPanel notifRow = GalleryHelpers.CreateWrapRow();
        notifRow.Add(
            GalleryHelpers.CreateActionButton(
                "Top-Right Success",
                NaiveButtonType.Success,
                true,
                () =>
                    NaiveNotification.Create(
                        owner,
                        "Deployment Complete",
                        "MewUI.NaiveUI packages built with zero warnings across net8.0 and net10.0.",
                        NaiveStatus.Success,
                        meta: "2026-12-13 12:00",
                        placement: NaiveNotificationPlacement.TopRight
                    )
            )
        );
        notifRow.Add(
            GalleryHelpers.CreateActionButton("Top-Left Info", NaiveButtonType.Info, true, () =>
                NaiveNotification.Create(
                    owner,
                    "Theme Synchronized",
                    "Palette tokens automatically adapt between Light and Dark modes.",
                    NaiveStatus.Info,
                    meta: "Just now",
                    placement: NaiveNotificationPlacement.TopLeft
                )
            )
        );
        notifRow.Add(
            GalleryHelpers.CreateActionButton(
                "Bottom-Right Warning",
                NaiveButtonType.Warning,
                true,
                () =>
                    NaiveNotification.Create(
                        owner,
                        "Quota Warning",
                        "Cache utilization has reached 85% of the configured budget.",
                        NaiveStatus.Warning,
                        placement: NaiveNotificationPlacement.BottomRight
                    )
            )
        );
        notifRow.Add(
            GalleryHelpers.CreateActionButton(
                "Bottom-Left Persistent Error",
                NaiveButtonType.Error,
                true,
                () =>
                    NaiveNotification.Create(
                        owner,
                        "Sync Interrupted",
                        "Unable to connect to remote endpoint. Click close to dismiss.",
                        NaiveStatus.Error,
                        placement: NaiveNotificationPlacement.BottomLeft,
                        durationMs: 0
                    )
            )
        );
        page.Add(new NaiveCard("Four-Corner Notification Stacks").Body(notifRow));

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaivePopconfirm"/> showcase page.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for confirmation feedback toasts.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildPopconfirm(Window owner)
    {
        StackPanel page = GalleryHelpers.CreatePage(
            "Popconfirm (NaivePopconfirm)",
            "Compact anchored confirmation popover for quick inline verification without opening a full modal."
        );

        NaivePopconfirm deleteConfirm = new(
            new NaiveButton("Delete Record").Type(NaiveButtonType.Error).Secondary(),
            "Are you sure you want to permanently delete this item?"
        )
        {
            Status = NaiveStatus.Error,
            PositiveText = "Delete",
            NegativeText = "Keep",
        };
        deleteConfirm.Confirmed += () =>
            NaiveMessage.Error(owner, "Record deleted via Popconfirm.");
        deleteConfirm.Cancelled += () => NaiveMessage.Info(owner, "Deletion cancelled.");

        NaivePopconfirm publishConfirm = new(
            new NaiveButton("Publish Build").Type(NaiveButtonType.Primary).Secondary(),
            "Publish this release to production channels?"
        )
        {
            Status = NaiveStatus.Warning,
            PositiveText = "Publish",
            NegativeText = "Not Yet",
        };
        publishConfirm.Confirmed += () => NaiveMessage.Success(owner, "Release published!");
        publishConfirm.Cancelled += () => NaiveMessage.Info(owner, "Publish aborted.");

        WrapPanel row = GalleryHelpers.CreateWrapRow(14.0);
        row.Add(deleteConfirm);
        row.Add(publishConfirm);
        page.Add(new NaiveCard("Semantic Popconfirm Triggers").Body(row));

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaivePopover"/> showcase page.
    /// </summary>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildPopover()
    {
        StackPanel page = GalleryHelpers.CreatePage(
            "Popover & Tooltip (NaivePopover)",
            "Floating anchored overlay surfaces supporting click-triggered popovers and compact hover dark tooltips."
        );

        NaivePopover clickPopover = new(
            new NaiveButton("Click Popover").Type(NaiveButtonType.Info).Secondary(),
            "This floating NaivePopover is anchored inside Window.OverlayLayer. Click outside or press Escape to dismiss.",
            NaivePopoverTrigger.Click
        );

        NaivePopover hoverTooltip = new NaivePopover(
            new NaiveButton("Hover Tooltip").Dashed(),
            "Compact dark NaiveUI tooltip surface!",
            NaivePopoverTrigger.Hover
        ).TooltipStyle();

        WrapPanel row = GalleryHelpers.CreateWrapRow(14.0);
        row.Add(clickPopover);
        row.Add(hoverTooltip);
        page.Add(new NaiveCard("Click Popover & Hover Tooltip").Body(row));

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveProgress"/> showcase page.
    /// </summary>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildProgress()
    {
        StackPanel page = GalleryHelpers.CreatePage(
            "Progress (NaiveProgress)",
            "Linear and circular progress indicators with outside/inside labels and semantic statuses."
        );

        NaiveProgress liveLine = new(64.0, NaiveStatus.Default);
        NaiveProgress insideLine = new NaiveProgress(
            78.0,
            NaiveStatus.Success
        ).SetIndicatorPlacement(NaiveProgressIndicatorPlacement.Inside);
        NaiveProgress warnLine = new(50.0, NaiveStatus.Warning);
        NaiveProgress errLine = new(35.0, NaiveStatus.Error);

        NaiveProgress liveCircle = new NaiveProgress(64.0, NaiveStatus.Default).SetType(
            NaiveProgressType.Circle
        );
        NaiveProgress successCircle = new NaiveProgress(100.0, NaiveStatus.Success).SetType(
            NaiveProgressType.Circle
        );
        NaiveProgress warningCircle = new NaiveProgress(72.0, NaiveStatus.Warning).SetType(
            NaiveProgressType.Circle
        );
        NaiveProgress errorCircle = new NaiveProgress(40.0, NaiveStatus.Error).SetType(
            NaiveProgressType.Circle
        );

        NaiveButton decBtn = new NaiveButton("-10%").Size(NaiveSize.Small);
        decBtn.Click += () =>
        {
            double next = Math.Max(0.0, liveLine.Percentage - 10.0);
            liveLine.Percentage = next;
            liveCircle.Percentage = next;
        };
        NaiveButton incBtn = new NaiveButton("+10%")
            .Type(NaiveButtonType.Primary)
            .Size(NaiveSize.Small);
        incBtn.Click += () =>
        {
            double next = Math.Min(100.0, liveLine.Percentage + 10.0);
            liveLine.Percentage = next;
            liveCircle.Percentage = next;
        };

        StackPanel lineStack = GalleryHelpers.CreateVerticalStack(12.0);
        WrapPanel controls = GalleryHelpers.CreateWrapRow();
        controls.Add(decBtn);
        controls.Add(incBtn);
        lineStack.Add(controls);
        lineStack.Add(liveLine);
        lineStack.Add(insideLine);
        lineStack.Add(warnLine);
        lineStack.Add(errLine);
        page.Add(
            new NaiveCard("Linear Progress (Outside, Inside & Semantic Statuses)").Body(lineStack)
        );

        WrapPanel circlesRow = GalleryHelpers.CreateWrapRow(20.0);
        circlesRow.Add(liveCircle);
        circlesRow.Add(successCircle);
        circlesRow.Add(warningCircle);
        circlesRow.Add(errorCircle);
        page.Add(new NaiveCard("Circular Ring Progress").Body(circlesRow));

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveResult"/> showcase page.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for footer button notifications.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildResult(Window owner)
    {
        StackPanel page = GalleryHelpers.CreatePage(
            "Result (NaiveResult)",
            "Full-page feedback states covering semantic statuses and HTTP 403 / 404 / 500 presets."
        );

        NaiveButton actionBtn = new NaiveButton("Back to Overview").Type(NaiveButtonType.Primary);
        actionBtn.Click += () => NaiveMessage.Success(owner, "Result footer action clicked.");

        NaiveResult result = new NaiveResult(
            NaiveResultStatus.Http404,
            "404 Resource Not Found",
            "Switch status presets above to preview every NaiveResult semantic and HTTP state."
        ).SetFooter(actionBtn);

        WrapPanel presetRow = GalleryHelpers.CreateWrapRow();
        (string Label, NaiveResultStatus Status, string Title, string Desc)[] presets =
        [
            (
                "404",
                NaiveResultStatus.Http404,
                "404 Not Found",
                "The requested resource could not be located."
            ),
            (
                "403",
                NaiveResultStatus.Http403,
                "403 Forbidden",
                "Some doors are always closed to you."
            ),
            (
                "500",
                NaiveResultStatus.Http500,
                "500 Server Error",
                "Server error may prove that you need more coffee."
            ),
            (
                "Success",
                NaiveResultStatus.Success,
                "Deployment Succeeded",
                "All NaiveUI components passed verification cleanly."
            ),
            (
                "Info",
                NaiveResultStatus.Info,
                "System Information",
                "Theme overrides update dynamically without restarting."
            ),
            (
                "Warning",
                NaiveResultStatus.Warning,
                "Pending Review",
                "Double-check migration settings before continuing."
            ),
            (
                "Error",
                NaiveResultStatus.Error,
                "Submission Failed",
                "Please check the highlighted fields and try again."
            ),
        ];

        foreach ((string label, NaiveResultStatus status, string title, string desc) in presets)
        {
            NaiveButton btn = new NaiveButton(label).Size(NaiveSize.Small).Secondary();
            btn.Click += () =>
            {
                result.Status = status;
                result.Title = title;
                result.Description = desc;
            };
            presetRow.Add(btn);
        }

        StackPanel cardBody = GalleryHelpers.CreateVerticalStack();
        cardBody.Add(presetRow);
        cardBody.Add(new NaiveDivider());
        cardBody.Add(result);
        page.Add(new NaiveCard("Interactive Result Presets").Body(cardBody));

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveSpin"/> showcase page.
    /// </summary>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildSpin()
    {
        StackPanel page = GalleryHelpers.CreatePage(
            "Spin (NaiveSpin)",
            "VSync breathing-arc spinner supporting standalone sizes, descriptions, custom stroke colors, and content overlay masks."
        );

        WrapPanel spinSizesRow = GalleryHelpers.CreateWrapRow(24.0);
        spinSizesRow.Add(new NaiveSpin().SetSize(NaiveSize.Small));
        spinSizesRow.Add(new NaiveSpin().SetSize(NaiveSize.Medium));
        spinSizesRow.Add(new NaiveSpin().SetSize(NaiveSize.Large));
        spinSizesRow.Add(
            new NaiveSpin()
                .SetSize(NaiveSize.Medium)
                .SetStroke(Color.FromHex("#2080F0"))
                .SetDescription("Loading...")
        );
        page.Add(new NaiveCard("Standalone Sizes & Description").Body(spinSizesRow));

        NaiveSpin wrappedSpin = new(
            new NaiveCard("Wrapped Content Area").Body(
                new NaiveText(
                    "When NaiveSpin.Show is true, this entire card is covered by a translucent mask and clicks underneath are blocked."
                )
            ),
            show: true,
            description: "Syncing workspace..."
        );

        NaiveButton toggleSpinBtn = new NaiveButton("Toggle Spin Overlay")
            .Type(NaiveButtonType.Primary)
            .Size(NaiveSize.Small);
        toggleSpinBtn.Click += () => wrappedSpin.Show = !wrappedSpin.Show;

        StackPanel overlayBody = GalleryHelpers.CreateVerticalStack(14.0);
        overlayBody.Add(toggleSpinBtn);
        overlayBody.Add(wrappedSpin);
        page.Add(new NaiveCard("Content Overlay Mask").Body(overlayBody));

        return page;
    }

    /// <summary>
    /// Opens an interactive sample <see cref="NaiveDrawer"/> docked to the requested window edge.
    /// </summary>
    /// <param name="owner">
    /// Host window.
    /// </param>
    /// <param name="placement">
    /// Target drawer edge.
    /// </param>
    private static void OpenSampleDrawer(Window owner, NaiveDrawerPlacement placement)
    {
        NaiveDrawerHandle? handle = null;
        StackPanel body = GalleryHelpers.CreateVerticalStack();
        body.Add(
            new NaiveText($"Docked to {placement} edge inside Window.OverlayLayer.").SetDepth(
                NaiveTypographyDepth.Depth2
            )
        );
        body.Add(new TextBox { Placeholder = "Drawer input field..." });
        body.Add(
            new NaiveAlert(
                "Overlay Composition",
                "Click the translucent backdrop, press Escape, or click Close to dismiss.",
                NaiveStatus.Info
            )
        );

        StackPanel footer = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 10.0,
            HorizontalAlignment = HorizontalAlignment.Right,
        };
        NaiveButton closeBtn = new NaiveButton("Close").Size(NaiveSize.Small);
        closeBtn.Click += () => handle?.Close();
        NaiveButton saveBtn = new NaiveButton("Save")
            .Type(NaiveButtonType.Primary)
            .Size(NaiveSize.Small);
        saveBtn.Click += () =>
        {
            handle?.Close();
            NaiveMessage.Success(owner, $"{placement} drawer saved!");
        };
        footer.Add(closeBtn);
        footer.Add(saveBtn);

        double size = placement is NaiveDrawerPlacement.Top or NaiveDrawerPlacement.Bottom
            ? 280.0
            : 380.0;
        handle = NaiveDrawer.Show(
            owner,
            new NaiveDrawerOptions
            {
                Title = $"{placement} Drawer",
                Placement = placement,
                Size = size,
                Content = body,
                Footer = footer,
            }
        );
    }
}
