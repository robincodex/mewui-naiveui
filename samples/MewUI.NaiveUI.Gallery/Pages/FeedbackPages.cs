using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using MewUI.NaiveUI.Controls;
using static MewUI.NaiveUI.Gallery.Localization.GalleryI18n;

namespace MewUI.NaiveUI.Gallery.Pages;

/// <summary>
/// Builds individual Gallery showcase pages for Feedback &amp; Overlay components
/// (Alert, Drawer, Message, Modal, Notification, Popconfirm, Popover, Progress, Result, Skeleton, and Spin).
/// </summary>
internal static class FeedbackPages
{
    /// <summary>
    /// Builds the dedicated <see cref="NaiveAlert"/> showcase page.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for feedback toasts.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildAlert(Window owner)
    {
        StackPanel page = GalleryHelpers.CreatePage(
            T("Alert (NaiveAlert)"),
            T(
                "Inline feedback banners supporting semantic types, smooth VSync dismiss transitions, BeforeClose guards, borderless style, and #header / #icon slots."
            )
        );

        // 1. Semantic alerts
        StackPanel alertStack = GalleryHelpers.CreateVerticalStack(10.0);
        alertStack.Add(
            new NaiveAlert(
                T("Default Alert"),
                T("Neutral container surface for general notices."),
                NaiveStatus.Default
            )
        );
        alertStack.Add(
            new NaiveAlert(
                T("Info Alert"),
                T("Informational banner styled from Sketch light/dark tokens."),
                NaiveStatus.Info
            )
        );
        alertStack.Add(
            new NaiveAlert(
                T("Success Alert"),
                T("Your changes have been synchronized."),
                NaiveStatus.Success
            )
        );
        alertStack.Add(
            new NaiveAlert(
                T("Warning Alert"),
                T("Review pending breaking changes before publishing."),
                NaiveStatus.Warning
            )
        );
        alertStack.Add(
            new NaiveAlert(
                T("Error Alert"),
                T("Connection timed out. Please retry shortly."),
                NaiveStatus.Error
            )
        );
        page.Add(new NaiveCard(T("Semantic Types")).Body(alertStack));

        // 2. Closable with VSync dismiss animation, Restore, and BeforeClose guard
        NaiveAlert animAlert = new NaiveAlert(
            T("Animated Closable Alert"),
            T(
                "Clicking the close button smoothly fades and collapses this banner via MewUI's VSync AnimationClock."
            ),
            NaiveStatus.Success
        ).Closable();
        animAlert.AfterLeave += () =>
            NaiveMessage.Info(owner, T("NaiveAlert finished AfterLeave animation."));

        bool allowClose = false;
        NaiveAlert guardedAlert = new NaiveAlert(
            T("Guarded Alert (BeforeClose)"),
            T("Dismissal is blocked until the checkbox below allows closing."),
            NaiveStatus.Warning
        ).Closable();
        guardedAlert.BeforeClose = () =>
        {
            if (!allowClose)
            {
                NaiveMessage.Warning(owner, T("BeforeClose returned false — close cancelled!"));
                return false;
            }

            return true;
        };

        CheckBox allowCheck = new()
        {
            Content = new TextBlock { Text = T("Allow closing guarded alert") },
            IsChecked = false,
        };
        allowCheck.CheckedChanged += checkedVal => allowClose = checkedVal == true;

        NaiveButton restoreBtn = new NaiveButton(T("Restore Alerts"))
            .Type(NaiveButtonType.Primary)
            .Secondary()
            .Size(NaiveSize.Small);
        restoreBtn.Click += () =>
        {
            animAlert.Restore();
            guardedAlert.Restore();
        };

        WrapPanel closeControls = GalleryHelpers.CreateWrapRow(14.0);
        closeControls.Add(restoreBtn);
        closeControls.Add(allowCheck);

        StackPanel closableStack = GalleryHelpers.CreateVerticalStack(10.0);
        closableStack.Add(closeControls);
        closableStack.Add(animAlert);
        closableStack.Add(guardedAlert);
        page.Add(
            new NaiveCard(T("Closable Animation, AfterLeave & BeforeClose Guard")).Body(
                closableStack
            )
        );

        // 3. Borderless, No-Icon, Single-Line, and Custom #header / #icon Slots
        StackPanel customStack = GalleryHelpers.CreateVerticalStack(10.0);
        customStack.Add(
            new NaiveAlert(
                T("Borderless Info Alert"),
                T(
                    "Bordered(false) removes the outer outline while preserving subtle semantic tint."
                ),
                NaiveStatus.Info
            ).Bordered(false)
        );
        customStack.Add(
            new NaiveAlert(
                string.Empty,
                T(
                    "Single-line alert without a title automatically vertically centers its leading icon."
                ),
                NaiveStatus.Success
            )
        );
        customStack.Add(
            new NaiveAlert(
                T("No-Icon Banner"),
                T("ShowIcon = false hides the leading icon completely for compact notices."),
                NaiveStatus.Warning
            )
            {
                ShowIcon = false,
            }
        );

        StackPanel customHeader = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8.0,
            VerticalAlignment = VerticalAlignment.Center,
        };
        customHeader.Add(new NaiveText(T("Custom #header Slot")).Strong());
        customHeader.Add(new NaiveTag("v2.0", NaiveStatus.Info).SetSize(NaiveSize.Small).Round());

        customStack.Add(
            new NaiveAlert()
                .SetStatus(NaiveStatus.Info)
                .SetIcon(new NaiveIcon(NaiveIconKind.Star, 20.0).SetColor(Color.FromHex("#722ED1")))
                .SetHeader(customHeader)
                .SetContent(
                    new NaiveText(
                        T(
                            "Both the leading #icon slot and #header slot accept arbitrary MewUI controls."
                        )
                    )
                )
        );
        page.Add(
            new NaiveCard(T("Borderless, Single-Line, No Icon & Custom Slots")).Body(customStack)
        );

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
            T("Drawer (NaiveDrawer)"),
            T(
                "Edge-docked sliding overlay panels with smooth VSync enter/leave transitions across all four edges."
            )
        );

        WrapPanel drawerRow = GalleryHelpers.CreateWrapRow();
        foreach (NaiveDrawerPlacement placement in Enum.GetValues<NaiveDrawerPlacement>())
        {
            NaiveDrawerPlacement edge = placement;
            drawerRow.Add(
                GalleryHelpers.CreateActionButton(
                    F("Open {0} Drawer", T(edge.ToString())),
                    NaiveButtonType.Primary,
                    secondary: edge != NaiveDrawerPlacement.Right,
                    () => OpenSampleDrawer(owner, edge)
                )
            );
        }

        page.Add(new NaiveCard(T("Placement (Right / Left / Top / Bottom)")).Body(drawerRow));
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
            T("Message (NaiveMessage)"),
            T(
                "Lightweight top-stacked OverlayLayer toasts with zero-jitter VSync slide animations and auto-dismiss."
            )
        );

        WrapPanel msgRow = GalleryHelpers.CreateWrapRow();
        msgRow.Add(
            new NaiveButton(T("Info"))
                .Type(NaiveButtonType.Info)
                .Secondary()
                .Also(b =>
                    b.Click += () => NaiveMessage.Info(owner, T("This is a NaiveUI info message."))
                )
        );
        msgRow.Add(
            new NaiveButton(T("Success"))
                .Type(NaiveButtonType.Success)
                .Secondary()
                .Also(b =>
                    b.Click += () =>
                        NaiveMessage.Success(
                            owner,
                            T("Operation completed successfully!"),
                            closable: true
                        )
                )
        );
        msgRow.Add(
            new NaiveButton(T("Warning"))
                .Type(NaiveButtonType.Warning)
                .Secondary()
                .Also(b =>
                    b.Click += () => NaiveMessage.Warning(owner, T("Disk quota is almost full."))
                )
        );
        msgRow.Add(
            new NaiveButton(T("Error"))
                .Type(NaiveButtonType.Error)
                .Secondary()
                .Also(b => b.Click += () => NaiveMessage.Error(owner, T("Failed to reach server.")))
        );
        msgRow.Add(
            new NaiveButton(T("Loading"))
                .Dashed()
                .Also(b =>
                    b.Click += () => NaiveMessage.Loading(owner, T("Syncing design tokens..."))
                )
        );
        page.Add(new NaiveCard(T("Toast Types")).Body(msgRow));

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
            T("Modal (NaiveModal)"),
            T(
                "Supports both in-window OverlayLayer modals and native OS Window.ShowDialogAsync modal dialogs."
            )
        );

        WrapPanel modalRow = GalleryHelpers.CreateWrapRow();

        NaiveButton overlayModalBtn = new NaiveButton(T("Overlay Modal")).Type(
            NaiveButtonType.Primary
        );
        overlayModalBtn.Click += async () =>
        {
            bool ok = await NaiveModal.ShowAsync(
                owner,
                new NaiveModalOptions
                {
                    Title = T("NaiveUI Overlay Modal"),
                    Message = T(
                        "Mounted directly into Window.OverlayLayer with a translucent mask scrim, click-outside dismissal, and Escape key handling."
                    ),
                    PositiveText = T("Accept"),
                    NegativeText = T("Cancel"),
                }
            );
            NaiveMessage.Info(
                owner,
                ok ? T("Overlay modal accepted.") : T("Overlay modal cancelled.")
            );
        };

        NaiveButton dangerDialogBtn = new NaiveButton(T("Danger Confirm"))
            .Type(NaiveButtonType.Error)
            .Secondary();
        dangerDialogBtn.Click += async () =>
        {
            bool ok = await NaiveModal.ConfirmAsync(
                owner,
                T("Delete Workspace?"),
                T("This action cannot be undone. All local snapshots will be cleared."),
                NaiveStatus.Error,
                T("Delete"),
                T("Keep")
            );
            if (ok)
            {
                NaiveMessage.Error(owner, T("Confirmed destructive action."));
            }
            else
            {
                NaiveMessage.Success(owner, T("Action safely cancelled."));
            }
        };

        NaiveButton nativeDialogBtn = new NaiveButton(T("Native OS Dialog Window")).Dashed();
        nativeDialogBtn.Click += async () =>
        {
            bool ok = await NaiveModal.ConfirmAsync(
                owner,
                T("Native ShowDialogAsync Mode"),
                T(
                    "This modal uses MewUI's native OS Window.ShowDialogAsync with NaiveUI styling applied."
                ),
                NaiveStatus.Info,
                T("OK"),
                T("Cancel"),
                NaiveModalMode.DialogWindow
            );
            NaiveMessage.Info(
                owner,
                ok ? T("Native dialog confirmed.") : T("Native dialog cancelled.")
            );
        };

        modalRow.Add(overlayModalBtn);
        modalRow.Add(dangerDialogBtn);
        modalRow.Add(nativeDialogBtn);
        page.Add(new NaiveCard(T("Overlay Modal, Danger Confirm & Native Dialog")).Body(modalRow));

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
            T("Notification (NaiveNotification)"),
            T(
                "Rich corner-stacked notifications with semantic icons, metadata timestamps, and auto or manual dismissal."
            )
        );

        WrapPanel notifRow = GalleryHelpers.CreateWrapRow();
        notifRow.Add(
            GalleryHelpers.CreateActionButton(
                T("Top-Right Success"),
                NaiveButtonType.Success,
                true,
                () =>
                    NaiveNotification.Create(
                        owner,
                        T("Deployment Complete"),
                        T(
                            "MewUI.NaiveUI packages built with zero warnings across net8.0 and net10.0."
                        ),
                        NaiveStatus.Success,
                        meta: "2026-12-13 12:00",
                        placement: NaiveNotificationPlacement.TopRight
                    )
            )
        );
        notifRow.Add(
            GalleryHelpers.CreateActionButton(T("Top-Left Info"), NaiveButtonType.Info, true, () =>
                NaiveNotification.Create(
                    owner,
                    T("Theme Synchronized"),
                    T("Palette tokens automatically adapt between Light and Dark modes."),
                    NaiveStatus.Info,
                    meta: T("Just now"),
                    placement: NaiveNotificationPlacement.TopLeft
                )
            )
        );
        notifRow.Add(
            GalleryHelpers.CreateActionButton(
                T("Bottom-Right Warning"),
                NaiveButtonType.Warning,
                true,
                () =>
                    NaiveNotification.Create(
                        owner,
                        T("Quota Warning"),
                        T("Cache utilization has reached 85% of the configured budget."),
                        NaiveStatus.Warning,
                        placement: NaiveNotificationPlacement.BottomRight
                    )
            )
        );
        notifRow.Add(
            GalleryHelpers.CreateActionButton(
                T("Bottom-Left Persistent Error"),
                NaiveButtonType.Error,
                true,
                () =>
                    NaiveNotification.Create(
                        owner,
                        T("Sync Interrupted"),
                        T("Unable to connect to remote endpoint. Click close to dismiss."),
                        NaiveStatus.Error,
                        placement: NaiveNotificationPlacement.BottomLeft,
                        durationMs: 0
                    )
            )
        );
        page.Add(new NaiveCard(T("Four-Corner Notification Stacks")).Body(notifRow));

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
            T("Popconfirm (NaivePopconfirm)"),
            T(
                "Anchored inline confirmation bubble with exact post-layout placement, semantic icons, custom #icon/#action slots, nullable buttons, and BeforeConfirm guards."
            )
        );

        // 1. Basic semantic triggers
        NaivePopconfirm deleteConfirm = new NaivePopconfirm(
            new NaiveButton(T("Delete Record")).Type(NaiveButtonType.Error).Secondary(),
            T("Are you sure you want to permanently delete this item?")
        )
            .SetStatus(NaiveStatus.Error)
            .SetPositiveText(T("Delete"))
            .SetNegativeText(T("Keep"));
        deleteConfirm.Confirmed += () =>
            NaiveMessage.Error(owner, T("Record deleted via Popconfirm."));
        deleteConfirm.Cancelled += () => NaiveMessage.Info(owner, T("Deletion cancelled."));

        NaivePopconfirm publishConfirm = new NaivePopconfirm(
            new NaiveButton(T("Publish Build")).Type(NaiveButtonType.Primary).Secondary(),
            T("Publish this release to production channels?")
        )
            .SetStatus(NaiveStatus.Warning)
            .SetPositiveText(T("Publish"))
            .SetNegativeText(T("Not Yet"));
        publishConfirm.Confirmed += () => NaiveMessage.Success(owner, T("Release published!"));
        publishConfirm.Cancelled += () => NaiveMessage.Info(owner, T("Publish aborted."));

        WrapPanel basicRow = GalleryHelpers.CreateWrapRow(14.0);
        basicRow.Add(deleteConfirm);
        basicRow.Add(publishConfirm);
        page.Add(new NaiveCard(T("Basic Semantic Popconfirm")).Body(basicRow));

        // 2. Placements (Top / Bottom / Left / Right)
        WrapPanel placementRow = GalleryHelpers.CreateWrapRow(14.0);
        foreach (NaivePopconfirmPlacement placement in Enum.GetValues<NaivePopconfirmPlacement>())
        {
            NaivePopconfirmPlacement dir = placement;
            NaivePopconfirm pc = new NaivePopconfirm(
                new NaiveButton(F("Placement: {0}", T(dir.ToString()))).Size(NaiveSize.Small),
                F(
                    "Anchored to the {0} edge of the trigger (auto-flips near viewport bounds).",
                    T(dir.ToString())
                )
            ).SetPlacement(dir);
            pc.Confirmed += () =>
                NaiveMessage.Success(owner, F("Confirmed ({0}).", T(dir.ToString())));
            placementRow.Add(pc);
        }

        NaivePopconfirm noArrowConfirm = new NaivePopconfirm(
            new NaiveButton(T("No Arrow")).Size(NaiveSize.Small).Quaternary(),
            T("ShowArrow = false renders a clean shadow card without a directional pointer.")
        )
            .SetShowArrow(false)
            .SetPlacement(NaivePopconfirmPlacement.Top);
        noArrowConfirm.Confirmed += () => NaiveMessage.Success(owner, T("Confirmed (No Arrow)."));
        placementRow.Add(noArrowConfirm);

        page.Add(
            new NaiveCard(T("Placements & Directional Arrow (Top / Bottom / Left / Right)")).Body(
                placementRow
            )
        );

        // 3. Custom Icon, No Icon, Single Button (NegativeText = null), and Custom #action Slot
        NaivePopconfirm customIconConfirm = new NaivePopconfirm(
            new NaiveButton(T("Custom Icon")).Type(NaiveButtonType.Info).Secondary(),
            T("Promote this branch to featured release?")
        )
            .SetIcon(new NaiveIcon(NaiveIconKind.Star, 18.0).SetColor(Color.FromHex("#722ED1")))
            .SetPositiveText(T("Promote"))
            .SetNegativeText(T("Later"));
        customIconConfirm.Confirmed += () => NaiveMessage.Success(owner, T("Branch promoted!"));

        NaivePopconfirm noIconConfirm = new NaivePopconfirm(
            new NaiveButton(T("No Icon & Confirm Only")).Dashed(),
            T("Acknowledge this notice? NegativeText is null so only Confirm appears.")
        )
            .SetShowIcon(false)
            .SetPositiveText(T("Got It"))
            .SetNegativeText(null);
        noIconConfirm.Confirmed += () => NaiveMessage.Info(owner, T("Notice acknowledged."));

        NaivePopconfirm customActionConfirm = null!;
        StackPanel customFooter = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6.0,
            HorizontalAlignment = HorizontalAlignment.Right,
        };
        NaiveButton customSkipBtn = new NaiveButton(T("Skip")).Size(NaiveSize.Tiny).Quaternary();
        customSkipBtn.Click += () =>
        {
            customActionConfirm.Close();
            NaiveMessage.Info(owner, T("Skipped via custom #action slot."));
        };
        NaiveButton customApplyBtn = new NaiveButton(T("Apply Now"))
            .Type(NaiveButtonType.Success)
            .Size(NaiveSize.Tiny);
        customApplyBtn.Click += () =>
        {
            customActionConfirm.Close();
            NaiveMessage.Success(owner, T("Applied via custom #action slot!"));
        };
        customFooter.Add(customSkipBtn);
        customFooter.Add(customApplyBtn);

        customActionConfirm = new NaivePopconfirm(
            new NaiveButton(T("Custom #action Slot")).Type(NaiveButtonType.Success).Secondary(),
            T("Choose a custom footer action:")
        )
            .SetStatus(NaiveStatus.Info)
            .SetAction(customFooter);

        WrapPanel advancedRow = GalleryHelpers.CreateWrapRow(14.0);
        advancedRow.Add(customIconConfirm);
        advancedRow.Add(noIconConfirm);
        advancedRow.Add(customActionConfirm);
        page.Add(
            new NaiveCard(T("Custom #icon, No Icon, Nullable Button & Custom #action")).Body(
                advancedRow
            )
        );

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
            T("Popover (NaivePopover)"),
            T(
                "Floating anchored overlay card with directional pointer arrows, 12-way placements, Click / Hover / Focus / Manual triggers, and rich custom content."
            )
        );

        // 1. Triggers (Hover, Click, Focus, Manual)
        NaivePopover hoverPopover = new NaivePopover(
            new NaiveButton(T("Hover")).Secondary(),
            T("Triggered on hover with a directional arrow and KeepAliveOnHover enabled."),
            NaivePopoverTrigger.Hover
        );

        NaivePopover clickPopover = new NaivePopover(
            new NaiveButton(T("Click")).Type(NaiveButtonType.Info).Secondary(),
            T("Click outside or press Escape to dismiss this floating NaivePopover."),
            NaivePopoverTrigger.Click
        );

        NaivePopover focusPopover = new NaivePopover(
            new NaiveInput(T("Focus me to open popover...")) { Width = 210.0 },
            T("Opened automatically while the input holds keyboard focus."),
            NaivePopoverTrigger.Focus
        );

        NaivePopover manualPopover = new NaivePopover(
            new NaiveButton(T("Manual Target")).Dashed(),
            T("Controlled programmatically via Open() / Close() / Toggle()."),
            NaivePopoverTrigger.Manual
        );
        NaiveButton manualToggleBtn = new NaiveButton(T("Toggle Manual")).Size(NaiveSize.Small);
        manualToggleBtn.Click += () => manualPopover.Toggle();

        WrapPanel triggerRow = GalleryHelpers.CreateWrapRow(12.0);
        triggerRow.Add(hoverPopover);
        triggerRow.Add(clickPopover);
        triggerRow.Add(focusPopover);
        triggerRow.Add(manualPopover);
        triggerRow.Add(manualToggleBtn);
        page.Add(new NaiveCard(T("Triggers (Hover / Click / Focus / Manual)")).Body(triggerRow));

        // 2. Placements & Arrow Toggle
        WrapPanel placementRow = GalleryHelpers.CreateWrapRow(10.0);
        NaivePopoverPlacement[] samplePlacements =
        [
            NaivePopoverPlacement.TopStart,
            NaivePopoverPlacement.Top,
            NaivePopoverPlacement.TopEnd,
            NaivePopoverPlacement.Left,
            NaivePopoverPlacement.Right,
            NaivePopoverPlacement.BottomStart,
            NaivePopoverPlacement.Bottom,
            NaivePopoverPlacement.BottomEnd,
        ];
        foreach (NaivePopoverPlacement placement in samplePlacements)
        {
            NaivePopoverPlacement p = placement;
            placementRow.Add(
                new NaivePopover(
                    new NaiveButton(p.ToString()).Size(NaiveSize.Small),
                    F("Popover anchored at {0} with a directional pointer arrow.", p),
                    NaivePopoverTrigger.Click
                ).SetPlacement(p)
            );
        }

        placementRow.Add(
            new NaivePopover(
                new NaiveButton(T("No Arrow")).Size(NaiveSize.Small).Quaternary(),
                T("ShowArrow = false omits the directional pointer triangle."),
                NaivePopoverTrigger.Click
            ).SetShowArrow(false)
        );
        page.Add(new NaiveCard(T("12-Way Placements & Arrow Toggle")).Body(placementRow));

        // 3. Rich Custom Content
        StackPanel richCard = new() { Orientation = Orientation.Vertical, Spacing = 8.0 };
        StackPanel richHeader = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8.0,
            VerticalAlignment = VerticalAlignment.Center,
        };
        richHeader.Add(new NaiveAvatar("UI").SetDiameter(28.0).Colors(Color.FromHex("#18A058")));
        richHeader.Add(new NaiveText("MewUI.NaiveUI").Strong());
        richHeader.Add(new NaiveTag("v0.22", NaiveStatus.Success).SetSize(NaiveSize.Tiny).Round());
        richCard.Add(richHeader);
        richCard.Add(
            new TextBlock
            {
                Text = T(
                    "Reusable PopoverContent elements detach cleanly on close and can be reopened repeatedly."
                ),
                FontSize = 13.0,
                MaxWidth = 260.0,
                TextWrapping = TextWrapping.Wrap,
            }
        );

        NaivePopover richPopover = new NaivePopover(
            new NaiveButton(T("Rich Custom Content")).Type(NaiveButtonType.Primary).Secondary(),
            string.Empty,
            NaivePopoverTrigger.Click
        )
        {
            PopoverContent = richCard,
            Placement = NaivePopoverPlacement.BottomStart,
        };

        WrapPanel richRow = GalleryHelpers.CreateWrapRow(12.0);
        richRow.Add(richPopover);
        page.Add(new NaiveCard(T("Custom Popover Content")).Body(richRow));

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveTooltip"/> showcase page.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for interactive feedback.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildTooltip(Window owner)
    {
        StackPanel page = GalleryHelpers.CreatePage(
            T("Tooltip (NaiveTooltip)"),
            T(
                "Mirrors n-tooltip with compact dark inverted surfaces, directional pointer arrows, 12-way placements, hover delay/keep-alive, Focus/Click/Manual triggers, and rich custom content."
            )
        );

        // 1. Basic & Triggers
        NaiveTooltip hoverTip = new(
            new NaiveButton(T("Hover Me")).Type(NaiveButtonType.Primary).Secondary(),
            T("If it's already like this, you might as well enjoy the moment.")
        );

        NaiveTooltip clickTip = new NaiveTooltip(
            new NaiveButton(T("Click Trigger")).Type(NaiveButtonType.Info).Secondary(),
            T("Click outside or press Escape to close this tooltip."),
            NaivePopoverPlacement.Top,
            NaivePopoverTrigger.Click
        );

        NaiveTooltip focusTip = new NaiveTooltip(
            new NaiveInput(T("Focus me for hint...")) { Width = 200.0 },
            T("Enter at least 8 characters including a symbol."),
            NaivePopoverPlacement.TopStart,
            NaivePopoverTrigger.Focus
        );

        NaiveTooltip manualTip = new NaiveTooltip(
            new NaiveButton(T("Manual Anchor")).Dashed(),
            T("Toggled manually via Open() / Close() / Toggle()."),
            NaivePopoverPlacement.Top,
            NaivePopoverTrigger.Manual
        );
        NaiveButton toggleManualBtn = new NaiveButton(T("Toggle Tooltip")).Size(NaiveSize.Small);
        toggleManualBtn.Click += () => manualTip.Toggle();

        WrapPanel basicRow = GalleryHelpers.CreateWrapRow(12.0);
        basicRow.Add(hoverTip);
        basicRow.Add(clickTip);
        basicRow.Add(focusTip);
        basicRow.Add(manualTip);
        basicRow.Add(toggleManualBtn);
        page.Add(new NaiveCard(T("Triggers (Hover / Click / Focus / Manual)")).Body(basicRow));

        // 2. All 12 Placements with Directional Arrows
        WrapPanel placementRow = GalleryHelpers.CreateWrapRow(10.0);
        foreach (NaivePopoverPlacement placement in Enum.GetValues<NaivePopoverPlacement>())
        {
            NaivePopoverPlacement dir = placement;
            placementRow.Add(
                new NaiveTooltip(
                    new NaiveButton(dir.ToString()).Size(NaiveSize.Small),
                    F("Tooltip placement: {0}", dir),
                    dir,
                    NaivePopoverTrigger.Hover
                )
            );
        }

        page.Add(new NaiveCard(T("12-Way Placements with Directional Arrow")).Body(placementRow));

        // 3. Arrow Toggle, Delay, Disabled & Rich Custom Content
        NaiveTooltip noArrowTip = new NaiveTooltip(
            new NaiveButton(T("No Arrow")).Quaternary(),
            T("ShowArrow = false renders a clean dark bubble without a pointer."),
            NaivePopoverPlacement.Top
        ).SetShowArrow(false);

        NaiveTooltip slowTip = new NaiveTooltip(
            new NaiveButton(T("Delayed (400ms)")).Secondary(),
            T("Appears after 400ms hover delay and stays 250ms on leave."),
            NaivePopoverPlacement.Top
        ).SetHoverTiming(delayMs: 400, durationMs: 250);

        NaiveTooltip disabledTip = new NaiveTooltip(
            new NaiveButton(T("Disabled Tooltip")).Dashed(),
            T("You will not see this while Disabled = true.")
        ).SetDisabled(true);

        StackPanel richTooltipBody = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8.0,
            VerticalAlignment = VerticalAlignment.Center,
        };
        richTooltipBody.Add(
            new NaiveIcon(NaiveIconKind.Info, 15.0)
            {
                VerticalAlignment = VerticalAlignment.Center,
            }.SetColor(Color.FromHex("#63E2B7"))
        );
        richTooltipBody.Add(
            new TextBlock
            {
                Text = T("Custom rich TooltipContent with icon & action"),
                FontSize = 13.0,
                Foreground = Color.FromHex("#FFFFFF"),
                VerticalAlignment = VerticalAlignment.Center,
            }
        );
        NaiveButton copyBtn = new NaiveButton(T("Ping"))
            .Size(NaiveSize.Tiny)
            .Type(NaiveButtonType.Primary);
        copyBtn.Click += () => NaiveMessage.Success(owner, T("Clicked inside rich NaiveTooltip!"));
        richTooltipBody.Add(copyBtn);

        NaiveTooltip richTip = new NaiveTooltip(
            new NaiveButton(T("Rich Content (Hover)")).Type(NaiveButtonType.Success).Secondary(),
            string.Empty,
            NaivePopoverPlacement.Bottom
        ).SetContent(richTooltipBody);

        WrapPanel extraRow = GalleryHelpers.CreateWrapRow(12.0);
        extraRow.Add(noArrowTip);
        extraRow.Add(slowTip);
        extraRow.Add(disabledTip);
        extraRow.Add(richTip);
        page.Add(
            new NaiveCard(T("Arrow Toggle, Hover Delay, Disabled & Rich Content")).Body(extraRow)
        );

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
            T("Progress (NaiveProgress)"),
            T(
                "Linear bars (with processing shimmer), circular rings, open-bottom dashboard gauges, and concentric multiple-circle rings."
            )
        );

        // 1. Interactive Linear Progress synced with Processing, Circle, and Dashboard
        NaiveProgress liveLine = new(64.0, NaiveStatus.Default);
        NaiveProgress processingLine = new NaiveProgress(64.0, NaiveStatus.Info)
            .SetIndicatorPlacement(NaiveProgressIndicatorPlacement.Inside)
            .SetProcessing(true);
        NaiveProgress insideLine = new NaiveProgress(
            78.0,
            NaiveStatus.Success
        ).SetIndicatorPlacement(NaiveProgressIndicatorPlacement.Inside);
        NaiveProgress warnLine = new(50.0, NaiveStatus.Warning);
        NaiveProgress errLine = new(35.0, NaiveStatus.Error);
        NaiveProgress customLine = new NaiveProgress(82.0)
            .SetColor(Color.FromHex("#722ED1"))
            .SetRailColor(Color.FromArgb(40, 114, 46, 209))
            .SetTrackHeight(12.0)
            .SetBorderRadius(2.0, 2.0)
            .SetFormatIndicator(p => $"{p:0} / 100");

        NaiveProgress liveCircle = new NaiveProgress(64.0, NaiveStatus.Default).SetType(
            NaiveProgressType.Circle
        );
        NaiveProgress successCircle = new NaiveProgress(100.0, NaiveStatus.Success).SetType(
            NaiveProgressType.Circle
        );
        NaiveProgress warningCircle = new NaiveProgress(72.0, NaiveStatus.Warning)
            .SetType(NaiveProgressType.Circle)
            .SetOffsetDegree(120.0);
        NaiveProgress errorCircle = new NaiveProgress(40.0, NaiveStatus.Error).SetType(
            NaiveProgressType.Circle
        );

        NaiveProgress liveDashboard = new NaiveProgress(64.0, NaiveStatus.Primary)
            .SetType(NaiveProgressType.Dashboard)
            .SetGap(75.0);
        NaiveProgress wideGapDashboard = new NaiveProgress(80.0, NaiveStatus.Info)
            .SetType(NaiveProgressType.Dashboard)
            .SetGap(120.0)
            .SetFormatIndicator(p => $"{p:0} km/h");
        NaiveProgress customDashboard = new NaiveProgress(45.0)
            .SetType(NaiveProgressType.Dashboard)
            .SetGap(90.0, 30.0)
            .SetColor(Color.FromHex("#EB2F96"));

        NaiveProgress multiCircle = new NaiveProgress()
            .SetMultipleCircles(
                [85.0, 68.0, 50.0, 32.0],
                [
                    Color.FromHex("#2080F0"),
                    Color.FromHex("#18A058"),
                    Color.FromHex("#F0A020"),
                    Color.FromHex("#D03050"),
                ]
            )
            .SetCircleMetrics(148.0, 7.0)
            .SetCircleGap(5.0)
            .SetFormatIndicator(_ => T("4 Rings"));

        NaiveButton decBtn = new NaiveButton("-10%").Size(NaiveSize.Small);
        decBtn.Click += () =>
        {
            double next = Math.Max(0.0, liveLine.Percentage - 10.0);
            liveLine.Percentage = next;
            processingLine.Percentage = next;
            liveCircle.Percentage = next;
            liveDashboard.Percentage = next;
        };
        NaiveButton incBtn = new NaiveButton("+10%")
            .Type(NaiveButtonType.Primary)
            .Size(NaiveSize.Small);
        incBtn.Click += () =>
        {
            double next = Math.Min(100.0, liveLine.Percentage + 10.0);
            liveLine.Percentage = next;
            processingLine.Percentage = next;
            liveCircle.Percentage = next;
            liveDashboard.Percentage = next;
        };

        StackPanel lineStack = GalleryHelpers.CreateVerticalStack(12.0);
        WrapPanel controls = GalleryHelpers.CreateWrapRow();
        controls.Add(decBtn);
        controls.Add(incBtn);
        lineStack.Add(controls);
        lineStack.Add(liveLine);
        lineStack.Add(processingLine);
        lineStack.Add(insideLine);
        lineStack.Add(warnLine);
        lineStack.Add(errLine);
        lineStack.Add(customLine);
        page.Add(
            new NaiveCard(
                T("Linear Progress (Processing Shimmer, Inside, Custom Radius & Formatter)")
            ).Body(lineStack)
        );

        WrapPanel circlesRow = GalleryHelpers.CreateWrapRow(20.0);
        circlesRow.Add(liveCircle);
        circlesRow.Add(successCircle);
        circlesRow.Add(warningCircle);
        circlesRow.Add(errorCircle);
        page.Add(new NaiveCard(T("Circular Progress (Semantic & OffsetDegree)")).Body(circlesRow));

        WrapPanel dashboardRow = GalleryHelpers.CreateWrapRow(24.0);
        dashboardRow.Add(liveDashboard);
        dashboardRow.Add(wideGapDashboard);
        dashboardRow.Add(customDashboard);
        dashboardRow.Add(multiCircle);
        page.Add(new NaiveCard(T("Dashboard Gauge & Multiple Circle Rings")).Body(dashboardRow));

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
            T("Result (NaiveResult)"),
            T(
                "Full-page feedback states covering semantic statuses and HTTP 403 / 404 / 500 presets."
            )
        );

        NaiveButton actionBtn = new NaiveButton(T("Back to Overview")).Type(
            NaiveButtonType.Primary
        );
        actionBtn.Click += () => NaiveMessage.Success(owner, T("Result footer action clicked."));

        NaiveResult result = new NaiveResult(
            NaiveResultStatus.Http404,
            T("404 Resource Not Found"),
            T("Switch status presets above to preview every NaiveResult semantic and HTTP state.")
        ).SetFooter(actionBtn);

        WrapPanel presetRow = GalleryHelpers.CreateWrapRow();
        (string Label, NaiveResultStatus Status, string Title, string Desc)[] presets =
        [
            (
                "404",
                NaiveResultStatus.Http404,
                T("404 Not Found"),
                T("The requested resource could not be located.")
            ),
            (
                "403",
                NaiveResultStatus.Http403,
                T("403 Forbidden"),
                T("Some doors are always closed to you.")
            ),
            (
                "500",
                NaiveResultStatus.Http500,
                T("500 Server Error"),
                T("Server error may prove that you need more coffee.")
            ),
            (
                T("Success"),
                NaiveResultStatus.Success,
                T("Deployment Succeeded"),
                T("All NaiveUI components passed verification cleanly.")
            ),
            (
                T("Info"),
                NaiveResultStatus.Info,
                T("System Information"),
                T("Theme overrides update dynamically without restarting.")
            ),
            (
                T("Warning"),
                NaiveResultStatus.Warning,
                T("Pending Review"),
                T("Double-check migration settings before continuing.")
            ),
            (
                T("Error"),
                NaiveResultStatus.Error,
                T("Submission Failed"),
                T("Please check the highlighted fields and try again.")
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
        page.Add(new NaiveCard(T("Interactive Result Presets")).Body(cardBody));

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveSkeleton"/> showcase page.
    /// </summary>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildSkeleton()
    {
        StackPanel page = GalleryHelpers.CreatePage(
            T("Skeleton (NaiveSkeleton)"),
            T(
                "Smooth VSync breathing placeholders for text blocks, pill bars, sharp squares, avatars, and loading cards."
            )
        );

        // 1. Text lines, Round, Sharp, and Circle variants
        StackPanel basicStack = GalleryHelpers.CreateVerticalStack(12.0);
        basicStack.Add(new NaiveSkeleton().SetText().SetRepeat(3));
        basicStack.Add(new NaiveSkeleton().SetText().SetRound().SetSize(220.0, 18.0));
        basicStack.Add(new NaiveSkeleton().SetSharp().SetSize(180.0, 24.0));

        WrapPanel shapeRow = GalleryHelpers.CreateWrapRow(16.0);
        shapeRow.Add(new NaiveSkeleton().SetCircle().SetSize(40.0));
        shapeRow.Add(new NaiveSkeleton().SetCircle().SetSize(56.0));
        shapeRow.Add(new NaiveSkeleton().SetRound().SetSize(120.0, 34.0));
        shapeRow.Add(new NaiveSkeleton().SetAnimated(false).SetSize(140.0, 34.0));
        basicStack.Add(shapeRow);
        page.Add(
            new NaiveCard(T("Text Lines (60% Last Line), Pill, Sharp, Circle & Static")).Body(
                basicStack
            )
        );

        // 2. Interactive Loading Switch toggling between Skeleton composition and real content
        bool isLoading = true;
        ContentControl previewHost = new();

        Element BuildSkeletonArticle()
        {
            StackPanel cardRow = new()
            {
                Orientation = Orientation.Horizontal,
                Spacing = 14.0,
                VerticalAlignment = VerticalAlignment.Top,
            };
            cardRow.Add(new NaiveSkeleton().SetCircle().SetSize(48.0));

            StackPanel lines = GalleryHelpers.CreateVerticalStack(10.0);
            lines.Add(new NaiveSkeleton().SetSize(180.0, 20.0));
            lines.Add(new NaiveSkeleton().SetText().SetRepeat(3));
            cardRow.Add(lines);
            return cardRow;
        }

        Element BuildLoadedArticle()
        {
            StackPanel cardRow = new()
            {
                Orientation = Orientation.Horizontal,
                Spacing = 14.0,
                VerticalAlignment = VerticalAlignment.Top,
            };
            cardRow.Add(
                new NaiveAvatar("NU").Round().SetDiameter(48.0).Colors(Color.FromHex("#18A058"))
            );

            StackPanel lines = GalleryHelpers.CreateVerticalStack(6.0);
            lines.Add(new NaiveHeading(T("MewUI.NaiveUI Architecture"), 4));
            lines.Add(
                new NaiveText(
                    T(
                        "Platform-agnostic NaiveUI design system components rendered directly on Aprillz.MewUI's hardware-accelerated pipeline with VSync motion and NativeAOT support."
                    )
                ).SetDepth(NaiveTypographyDepth.Depth2)
            );
            cardRow.Add(lines);
            return cardRow;
        }

        previewHost.Content = BuildSkeletonArticle();

        NaiveSwitch loadingSwitch = new(true)
        {
            CheckedText = T("Loading"),
            UncheckedText = T("Loaded"),
        };
        loadingSwitch.CheckedChanged += active =>
        {
            isLoading = active;
            previewHost.Content = isLoading ? BuildSkeletonArticle() : BuildLoadedArticle();
        };

        StackPanel toggleStack = GalleryHelpers.CreateVerticalStack(14.0);
        toggleStack.Add(loadingSwitch);
        toggleStack.Add(previewHost);
        page.Add(new NaiveCard(T("Interactive Loading Composition")).Body(toggleStack));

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
            T("Spin (NaiveSpin)"),
            T(
                "VSync breathing-arc spinner supporting standalone sizes, descriptions, custom stroke colors, and content overlay masks."
            )
        );

        WrapPanel spinSizesRow = GalleryHelpers.CreateWrapRow(24.0);
        spinSizesRow.Add(new NaiveSpin().SetSize(NaiveSize.Small));
        spinSizesRow.Add(new NaiveSpin().SetSize(NaiveSize.Medium));
        spinSizesRow.Add(new NaiveSpin().SetSize(NaiveSize.Large));
        spinSizesRow.Add(
            new NaiveSpin()
                .SetSize(NaiveSize.Medium)
                .SetStroke(Color.FromHex("#2080F0"))
                .SetDescription(T("Loading..."))
        );
        page.Add(new NaiveCard(T("Standalone Sizes & Description")).Body(spinSizesRow));

        NaiveSpin wrappedSpin = new(
            new NaiveCard(T("Wrapped Content Area")).Body(
                new NaiveText(
                    T(
                        "When NaiveSpin.Show is true, this entire card is covered by a translucent mask and clicks underneath are blocked."
                    )
                )
            ),
            show: true,
            description: T("Syncing workspace...")
        );

        NaiveButton toggleSpinBtn = new NaiveButton(T("Toggle Spin Overlay"))
            .Type(NaiveButtonType.Primary)
            .Size(NaiveSize.Small);
        toggleSpinBtn.Click += () => wrappedSpin.Show = !wrappedSpin.Show;

        StackPanel overlayBody = GalleryHelpers.CreateVerticalStack(14.0);
        overlayBody.Add(toggleSpinBtn);
        overlayBody.Add(wrappedSpin);
        page.Add(new NaiveCard(T("Content Overlay Mask")).Body(overlayBody));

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
            new NaiveText(
                F("Docked to {0} edge inside Window.OverlayLayer.", T(placement.ToString()))
            ).SetDepth(NaiveTypographyDepth.Depth2)
        );
        body.Add(new TextBox { Placeholder = T("Drawer input field...") });
        body.Add(
            new NaiveAlert(
                T("Overlay Composition"),
                T("Click the translucent backdrop, press Escape, or click Close to dismiss."),
                NaiveStatus.Info
            )
        );

        StackPanel footer = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 10.0,
            HorizontalAlignment = HorizontalAlignment.Right,
        };
        NaiveButton closeBtn = new NaiveButton(T("Close")).Size(NaiveSize.Small);
        closeBtn.Click += () => handle?.Close();
        NaiveButton saveBtn = new NaiveButton(T("Save"))
            .Type(NaiveButtonType.Primary)
            .Size(NaiveSize.Small);
        saveBtn.Click += () =>
        {
            handle?.Close();
            NaiveMessage.Success(owner, F("{0} drawer saved!", T(placement.ToString())));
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
                Title = F("{0} Drawer", T(placement.ToString())),
                Placement = placement,
                Size = size,
                Content = body,
                Footer = footer,
            }
        );
    }
}
