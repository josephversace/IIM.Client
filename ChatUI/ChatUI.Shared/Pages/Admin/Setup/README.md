# Setup Flow Redesign

## Philosophy: Aggressive Defaults

The old flow exposed every configuration option upfront. The new flow makes smart decisions automatically and only asks users for what truly requires their input.

## Before vs After

| Old Flow | New Flow |
|----------|----------|
| 6+ screens with scrolling | 5 screens, no scrolling |
| System check bullet list | Silent check → action cards only if blocked |
| Model tier + DB scale (separate) | Single "size" selection (combined) |
| Storage configuration screen | Auto-configured with encryption |
| Advanced storage tiers | Moved to Settings (post-setup) |
| "System Administrator" form | Simple "Create account" |
| Technical language throughout | Friendly, Apple-like language |

## New Flow Architecture

```
┌─────────────────────────────────────────────────────────────┐
│                        App Launch                            │
│                            ↓                                 │
│                   [Silent System Check]                      │
│                      ↓           ↓                           │
│                 All good?    Blockers?                       │
│                    ↓              ↓                          │
│               Welcome      PrerequisiteInstaller             │
│                    ↓              ↓                          │
│                    └──────┬───────┘                          │
│                           ↓                                  │
│                    SizeSelector                              │
│              (combines tier + db + storage)                  │
│                           ↓                                  │
│                     AccountSetup                             │
│                           ↓                                  │
│                    SetupProgress                             │
│              (docker-compose runs here)                      │
│                           ↓                                  │
│                    SetupComplete                             │
│                           ↓                                  │
│                      Main App                                │
└─────────────────────────────────────────────────────────────┘
```

## Files

### Components

| File | Purpose |
|------|---------|
| `Start.razor` | Main orchestrator - controls flow state |
| `SetupWelcome.razor` | "Your AI. Your data." opening screen |
| `PrerequisiteInstaller.razor` | Action-oriented dependency installer (only shows if needed) |
| `SizeSelector.razor` | Coffee cup sizing - combines tier/db/storage selection |
| `AccountSetup.razor` | Simple email + password |
| `SetupProgress.razor` | Friendly progress during docker-compose |
| `SetupComplete.razor` | Celebration + launch |

### Styles

| File | Purpose |
|------|---------|
| `Setup.razor.css` | Shared styles for all setup components |

## Migration Guide

### 1. Replace Start.razor
Copy the new `Start.razor` over your existing one. The new orchestrator handles:
- Silent system checking
- Conditional prerequisite flow
- Combined tier/db/storage configuration

### 2. Add New Components
Add these new components to your project:
- `SetupWelcome.razor`
- `PrerequisiteInstaller.razor`
- `SizeSelector.razor`
- `AccountSetup.razor`
- `SetupProgress.razor`
- `SetupComplete.razor`

### 3. Update or Remove Old Components
These components are no longer needed in the setup flow:
- `SystemChecker.razor` - replaced by silent check + PrerequisiteInstaller
- `FoundryTier.razor` - replaced by SizeSelector
- `DatabaseSelector.razor` - merged into SizeSelector
- `StorageConfiguration.razor` - auto-configured (move to Settings if needed)

### 4. Add the CSS
Add `Setup.razor.css` to your project. It uses CSS variables so it works with both light and dark modes.

### 5. Wire Up Prerequisites
The `PrerequisiteInstaller.razor` has placeholder install actions. Wire these up to your existing installer service:

```csharp
private async Task InstallWsl2()
{
    // Your existing WSL install logic
    await YourInstallerService.InstallWsl2Async();
}

private async Task InstallPodman()
{
    // Your existing Podman install logic  
    await YourInstallerService.InstallPodmanAsync();
}

private async Task InstallFoundry()
{
    // Your existing Foundry install logic
    await YourInstallerService.InstallFoundryAsync();
}
```

## Models

The components use your existing models:
- `SystemCheckResult`
- `InstallContext`
- `AdminAccountModel`
- `IdentitySetupModel`
- `DatabaseConfig`
- `StorageConfig`
- `SeparationLevel`

One new record is added in `SizeSelector.razor`:
```csharp
public record SizeSelection(string TierId, string DisplayName);
```

## Aggressive Defaults Applied

### Size → Everything
When user picks a size, we auto-configure:

| Size | Tier | Database | Storage |
|------|------|----------|---------|
| Micro | micro | SQLite | Encrypted quarantine |
| Mini | mini | SQL Express | Encrypted quarantine |
| Small | small | PostgreSQL | Encrypted quarantine |

### Storage
Always encrypted quarantine at `~/.iim/storage/quarantine`. Advanced tiers moved to Settings.

### Identity
Default roles auto-created:
- SystemAdmin (system)
- Viewer (system)
- Investigator
- Analyst

SSO configuration moved to Settings.

## Post-Setup Settings

These features are still available but moved to post-setup Settings:
- Advanced storage tiers (Low/Medium/High with classification)
- Additional users and roles
- SSO configuration (Azure AD, Okta, etc.)
- Custom database connections

## Design Language

- **Typography**: System fonts, large sizes (32-56px headers)
- **Colors**: Indigo accent (#6366f1), green success (#22c55e)
- **Spacing**: Generous padding, centered content
- **Animations**: Subtle fadeInUp on screen transitions
- **Tone**: Friendly, not technical ("Your AI" not "System Administrator")
