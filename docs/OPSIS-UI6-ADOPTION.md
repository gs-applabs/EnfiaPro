# Opsis.UI 6 — safe WPF palette contract

A uniquely keyed, opt-in resource dictionary is now available through `Themes/opsis-ui6-light.xaml` (Opsis.UI 0.6.0, the only dictionary merged in App.xaml). Existing tax forms, resource keys (`BgBrush`, `CardBrush`, `AccentBrush`, etc.), DataGrid and TabControl templates remain unchanged.

To use shared design in a *new* view only, explicitly set `Style="{StaticResource OpsisCardStyle}"` on a Border, or `Style="{StaticResource OpsisDataGridStyle}"` for a specialized grid. Do not globally restyle tax tables, input fields or printed reports: their accessibility and data density require separate checks.

This is a resource-layer integration, **not a completed visual redesign**. Do WPF build, DPI and keyboard/tab-order checks before merge. Sync palettes from `gs-applabs/Opsis.UI`'s deterministic `tools/export-ui6-tokens.py` output.
