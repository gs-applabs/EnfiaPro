# Opsis.UI 6 — safe WPF palette contract

A uniquely keyed, opt-in resource dictionary is now available through `Themes/opsis-ui6-light.xaml` (Opsis.UI 0.6.0, the only dictionary merged in App.xaml). Existing tax forms, resource keys (`BgBrush`, `CardBrush`, `AccentBrush`, etc.), DataGrid and TabControl templates remain unchanged.

To use shared design in a *new* view only, explicitly set `Style="{StaticResource OpsisCardStyle}"` on a Border, or `Style="{StaticResource OpsisDataGridStyle}"` for a specialized grid. Do not globally restyle tax tables, input fields or printed reports: their accessibility and data density require separate checks.

This is a resource-layer integration, **not a completed visual redesign**. Do WPF build, DPI and keyboard/tab-order checks before merge. Sync palettes only from the approved public `gs-applabs/Opsis.UI-public` deterministic `tools/export-ui6-tokens.py` output, `design/wpf/opsis-ui6-light.xaml`. The current dictionary is a historical offline snapshot, not an automatic download or a byte-identical copy of the development candidate.

## Canonical dependency transition

- Retain the current production resource unchanged; Git blob `744f4c539283081e67c8b7a5dcabaefff4127d18`.
- Public development reference (not approved for production): [`design/wpf/opsis-ui6-light.xaml`](https://github.com/gs-applabs/Opsis.UI-public/blob/869577c3a0d588afa1337a0f75d4af28331d8ff5/design/wpf/opsis-ui6-light.xaml), Git blob `edb834942943fd78d09a47070d1039624c36b493`.
- Adopt only an explicitly accepted public source revision, verify export consistency and record the actual resource hash before changing the vendored file. No private checkout is required for future refreshes. Do not mix this token-only integration with binary WPF or WinForms packages.
