# R4.1 01E — ENFIA Pro security branch reconciliation

Compared complete trees at common ancestor 2b306f89db948aa653bc3ae599555b1901b292aa. The two security branch commits affect three overlapping files. Current main already retains HTTPS-only rules, no redirects, bounded download, SHA256, exact version, draft exclusion, unique JSON fields, exclusive update lease, atomic writes and expanded test source. Current CI retains read-only permissions and .NET 11. No obsolete code replay.

Additional source change: normalize destination to an absolute path before directory creation so the existing safe update path also handles a relative file name. Preserve existing rules and calculations; no change to legal/tax data or admission policy. No runtime tests, build, release or legal certification performed. Separate WPF integration branch (24 changed paths) remains to be reconciled; do not promote frozen binary pins arbitrarily.
