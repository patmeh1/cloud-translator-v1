# Azure architecture icon pack

This folder hosts the **official Microsoft Azure architecture icons** that the
`VisioMcpAgent` references when emitting a Visio MCP spec. Each `manifest.json`
entry points the spec at a concrete `.svg` file inside this folder so the
[Visio MCP server](https://marketplace.visualstudio.com/items?itemName=DeveshPrasad.visio-mcp-server)
can drop production-quality shapes into the generated diagram instead of plain
boxes.

## Source

- Page: <https://learn.microsoft.com/en-us/azure/architecture/icons/>
- Current version pinned by `refresh.sh`: **V22** (Aug 2025)
- Direct ZIP (used by the script): `https://arch-center.azureedge.net/icons/Azure_Public_Service_Icons_V22.zip`

## Microsoft terms (verbatim)

> Microsoft permits the use of these icons in architectural diagrams, training
> materials, or documentation. You can copy, distribute, and display the icons
> only for the permitted use unless granted explicit permission by Microsoft.
> Microsoft reserves all other rights.

The Cloud Translator project uses the icons exclusively to render
**architectural diagrams** about Azure target architectures, which falls
within the permitted use. **Do not** crop, flip, rotate, distort, or use the
icons to represent non-Microsoft products.

## Layout

```
assets/azure-icons/
├── README.md                 # this file (tracked)
├── manifest.json             # service-token → SVG path map (tracked)
├── refresh.sh                # idempotent ZIP fetch + unzip (tracked)
├── azure-icons-v22.zip       # gitignored
└── svg/                      # gitignored, populated by refresh.sh
    └── Azure_Public_Service_Icons/Icons/
        ├── compute/...
        ├── databases/...
        └── ...
```

## Refresh

```sh
./assets/azure-icons/refresh.sh
```

The script is idempotent and safe to re-run. To upgrade to a newer version,
edit the `VERSION` variable at the top of `refresh.sh`, then re-run it. After
upgrading you may want to regenerate `manifest.json` (filenames sometimes shift
between releases — most icons stay stable but new categories are added).
