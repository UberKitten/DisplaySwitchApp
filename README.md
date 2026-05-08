# DisplaySwitchApp

CCD-based Windows display configuration CLI. Used by `~/bin/display-switch.ps1`
to flip between the ultrawide/TV/iPad/mirror layouts.

## Commands

```
DisplaySwitchApp list                         List all displays + DPI
DisplaySwitchApp extend <name> [name2] ...    Enable in extend mode
DisplaySwitchApp clone <name> [name2] ...    Enable in clone mode
DisplaySwitchApp only <name>                 Enable single display only
DisplaySwitchApp primary <name>               Set primary display
DisplaySwitchApp dpi <name> <percent>         Set DPI scaling
DisplaySwitchApp getdpi                       Show DPI for active displays
DisplaySwitchApp mirror <mirror> <primary>    Make <mirror> clone <primary>'s source
```

## Build

Local:

```powershell
./build.ps1
```

This publishes a framework-dependent single-file exe at
`publish/DisplaySwitchApp.exe`. Requires .NET 10 SDK locally and .NET 10
runtime on whatever runs it.

CI builds the same exe on every push and uploads it as a workflow artifact.
