using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkTreeViewPage : ISamplePage
{
    public string PageId => "layout/wktreeview";
    public string Category => "Layout";
    public string Title => "WkTreeView";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        int expandedEvents = 0;
        int invokedCount = 0;
        Diagnostics["selectedId"] = "-";
        Diagnostics["expandedEvents"] = 0;
        Diagnostics["archivesExpanded"] = false;
        Diagnostics["invokedCount"] = 0;

        WkLabel log = new()
        {
            Text = "Selected: - | ExpandedEvents: 0 | Invoked: 0",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        WkTreeNode[] sampleNodes =
        [
            new()
            {
                Id = "projects",
                Label = "Projects",
                Glyph = MaterialGlyphs.Folder,
                ExpandedGlyph = MaterialGlyphs.FolderOpen,
                IsInitiallyExpanded = true,
                Children = (WkTreeNode[])
                    [
                        new()
                        {
                            Id = "field-ops",
                            Label = "Field Ops",
                            Glyph = MaterialGlyphs.Folder,
                            ExpandedGlyph = MaterialGlyphs.FolderOpen,
                            BadgeText = "2",
                            BadgeTone = WkTone.Info,
                            IsInitiallyExpanded = true,
                            Children = (WkTreeNode[])
                                [
                                    new()
                                    {
                                        Id = "inspections",
                                        Label = "Inspections",
                                        Glyph = MaterialGlyphs.Description,
                                        BadgeText = "Active",
                                        BadgeTone = WkTone.Success,
                                    },
                                    new()
                                    {
                                        Id = "reports",
                                        Label = "Legacy Reports (Disabled)",
                                        Glyph = MaterialGlyphs.InsertDriveFile,
                                        IsEnabled = false,
                                    },
                                ],
                        },
                    ],
            },
            new()
            {
                Id = "archives",
                Label = "Archives",
                Glyph = MaterialGlyphs.Folder,
                ExpandedGlyph = MaterialGlyphs.FolderOpen,
                Children = (WkTreeNode[])
                    [
                        new()
                        {
                            Id = "archive-2025",
                            Label = "2025 Snapshot",
                            Glyph = MaterialGlyphs.Article,
                        },
                    ],
            },
        ];

        WkTreeView tree = new() { ShowCard = true, Nodes = sampleNodes };

        void SyncLog()
        {
            string sel = tree.SelectedNodeId ?? "-";
            Diagnostics["selectedId"] = sel;
            Diagnostics["expandedEvents"] = expandedEvents;
            Diagnostics["archivesExpanded"] = tree.IsExpanded("archives");
            Diagnostics["invokedCount"] = invokedCount;
            log.Text =
                $"Selected: {sel} | ExpandedEvents: {expandedEvents} | Invoked: {invokedCount}";
        }

        tree.SelectionChanged += (_, _) => SyncLog();
        tree.NodeInvoked += (_, _) =>
        {
            invokedCount++;
            SyncLog();
        };
        tree.NodeExpandedChanged += (_, _) =>
        {
            expandedEvents++;
            SyncLog();
        };

        WkButton expandAllBtn = new()
        {
            Text = "Expand All",
            Variant = WkButtonVariant.Outlined,
            Size = WkSize.Small,
        };
        WkButton collapseAllBtn = new()
        {
            Text = "Collapse All",
            Variant = WkButtonVariant.Outlined,
            Size = WkSize.Small,
        };
        expandAllBtn.Clicked += (_, _) =>
        {
            tree.ExpandAll();
            SyncLog();
        };
        collapseAllBtn.Clicked += (_, _) =>
        {
            tree.CollapseAll();
            SyncLog();
        };

        WkTreeView plainTree = new()
        {
            ShowCard = false,
            ToggleExpandOnRowTap = true,
            Nodes = (WkTreeNode[])
                [
                    new()
                    {
                        Id = "settings",
                        Label = "Settings",
                        Glyph = MaterialGlyphs.Settings,
                        IsInitiallyExpanded = true,
                        Children = (WkTreeNode[])
                            [
                                new()
                                {
                                    Id = "sync",
                                    Label = "Sync Rules",
                                    Glyph = MaterialGlyphs.Article,
                                },
                            ],
                    },
                ],
        };

        Targets["tree-card"] = tree;
        Targets["tree-expand-all"] = expandAllBtn;
        Targets["tree-collapse-all"] = collapseAllBtn;

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(
            body,
            "Diagnostics",
            log,
            SamplePageHelpers.Row(expandAllBtn, collapseAllBtn)
        );
        SamplePageHelpers.AddSection(body, "Card Variant (Chevron Toggle)", tree);
        SamplePageHelpers.AddSection(body, "Plain Variant (Row Tap Toggles)", plainTree);
        return scroll;
    }
}
