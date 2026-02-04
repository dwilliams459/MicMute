# .NET 8.0 Upgrade Plan

## Execution Steps

Execute steps below sequentially one by one in the order they are listed.

1. Validate that an .NET 8.0 SDK required for this upgrade is installed on the machine and if not, help to get it installed.
2. Ensure that the SDK version specified in global.json files is compatible with the .NET 8.0 upgrade.
3. Upgrade MicMute\MicMute.csproj

## Settings

This section contains settings and data used by execution steps.

### Excluded projects

Table below contains projects that do belong to the dependency graph for selected projects and should not be included in the upgrade.

| Project name | Description |
|:-------------|:-----------:|
| *(none)* | *(none)* |

### Aggregate NuGet packages modifications across all projects

NuGet packages used across all selected projects or their dependencies that need version update in projects that reference them.

| Package Name | Current Version | New Version | Description |
|:-------------|:---------------:|:-----------:|:------------|
| AudioSwitcher.AudioApi | 4.0.0-alpha5 |  | Not compatible with .NET 8.0; replace with NAudio APIs |
| AudioSwitcher.AudioApi.CoreAudio | 4.0.0-alpha5 |  | Not compatible with .NET 8.0; replace with NAudio APIs |
| Costura.Fody | 4.1.0 | 6.0.0 | Update required for .NET 8.0 compatibility |
| System.Runtime.CompilerServices.Unsafe | 4.5.2 | 6.1.2 | Update to latest recommended version |
| System.Threading.Tasks.Extensions | 4.5.3 |  | Functionality included in net8.0 framework |
| System.ValueTuple | 4.5.0 |  | Functionality included in net8.0 framework |

### Project upgrade details

#### MicMute\MicMute.csproj modifications

Project properties changes:
  - Convert project file to SDK-style format.
  - Target framework should be changed from `net48` to `net8.0-windows`.

NuGet packages changes:
  - AudioSwitcher.AudioApi should be removed and replaced by NAudio APIs suitable for net8.0.
  - AudioSwitcher.AudioApi.CoreAudio should be removed and replaced by NAudio APIs suitable for net8.0.
  - Costura.Fody should be updated from `4.1.0` to `6.0.0`.
  - System.Runtime.CompilerServices.Unsafe should be updated from `4.5.2` to `6.1.2`.
  - System.Threading.Tasks.Extensions should be removed because functionality is now provided by the framework.
  - System.ValueTuple should be removed because functionality is now provided by the framework.

Feature upgrades:
  - Replace existing AudioSwitcher usage with NAudio equivalents to manage microphone devices and mute/unmute functionality.

Other changes:
  - Add any additional net8.0 compatibility fixes identified during testing.
