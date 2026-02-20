# .NET 10 Upgrade Plan

## Plan Metadata

| Property | Value |
|----------|-------|
| **Scenario** | .NET Version Upgrade |
| **Source Framework** | .NET 8.0 |
| **Target Framework** | .NET 10.0 (LTS) |
| **Solution** | Authentication_Authorization_ASP_NET_Core.sln |
| **Projects to Upgrade** | 11 |
| **Already Upgraded** | 4 |
| **Estimated Effort** | Low |
| **Risk Level** | Low |

---

## Executive Summary

This plan upgrades 11 ASP.NET Core Razor Pages projects from .NET 8.0 to .NET 10.0. The upgrade is straightforward due to:
- Independent projects with no inter-project dependencies
- Modern SDK-style project files already in use
- 4 similar projects already successfully upgraded as reference
- Standard authentication package patterns throughout

---

## Migration Strategy

### Approach: Parallel Bulk Update

Given that all 11 projects are independent (no project references between them), we will execute a **parallel update strategy**:

1. Update all project files simultaneously
2. Update NuGet packages across all projects
3. Build and validate the entire solution
4. Fix any compilation issues

This approach is optimal because:
- No dependency ordering required
- Faster than sequential updates
- Solution-wide validation catches all issues at once

---

## Pre-Upgrade Checklist

- [ ] Ensure .NET 10 SDK is installed (`dotnet --list-sdks`)
- [ ] Verify Visual Studio 2022 17.12+ or VS Code with C# Dev Kit
- [ ] Backup complete (upgrade branch: `upgrade-to-NET10` created from `main`)
- [ ] Review third-party package compatibility (AspNet.Security.OAuth.GitHub)

---

## Phase 1: Project File Updates

### Task 1.1: Update Target Framework Monikers

Update `<TargetFramework>` from `net8.0` to `net10.0` in all 11 project files:

| Project File | Change |
|--------------|--------|
| Chapter_1_Basic\Chapter_1_Basic.csproj | `net8.0` → `net10.0` |
| Chapter_2_Ext_Auth\Chapter_2_Ext.csproj | `net8.0` → `net10.0` |
| Chapter_3_Ext_Auth_Adv\Chapter_3_Ext_Adv.csproj | `net8.0` → `net10.0` |
| Chapter_4_Ext_Auth_Flexible\Chapter_4_Ext_Auth_Flexible.csproj | `net8.0` → `net10.0` |
| Chapter_5_Open_Id\Chapter_5_Open_Id.csproj | `net8.0` → `net10.0` |
| Chapter_6_Open_Id_Api_Access\Chapter_6_Open_Id_Api_Access.csproj | `net8.0` → `net10.0` |
| Chapter_7_Refresh_Tokens\Chapter_7_Refresh_Tokens.csproj | `net8.0` → `net10.0` |
| Chapter_8_Scope_Authorization_Read_Only\Chapter_8_Scope_Authorization_Read_Only.csproj | `net8.0` → `net10.0` |
| Chapter_8_Scope_Authorization_Full_Access\Chapter_8_Scope_Authorization_Full_Access.csproj | `net8.0` → `net10.0` |
| Chapter_9_Claims_Authorization\Chapter_9_Claims_Authorization.csproj | `net8.0` → `net10.0` |
| Chapter_10_Resource_Authorization\Chapter_10_Resource_Authorization.csproj | `net8.0` → `net10.0` |

---

## Phase 2: NuGet Package Updates

### Task 2.1: Update Microsoft Authentication Packages

| Package | From | To | Affected Projects |
|---------|------|----|-------------------|
| `Microsoft.AspNetCore.Authentication.OpenIdConnect` | 8.0.11 | 10.0.1 | 10 projects |
| `Microsoft.AspNetCore.Authentication.Facebook` | 8.0.11 | 10.0.1 | Chapter_1_Basic |

### Task 2.2: Update Third-Party OAuth Package

| Package | From | To | Affected Projects |
|---------|------|----|-------------------|
| `AspNet.Security.OAuth.GitHub` | 8.3.0 | 10.0.0 | 10 projects |

**Note**: Verify package availability on NuGet.org before execution. If 10.x is unavailable, check for latest compatible version.

---

## Phase 3: Build and Validation

### Task 3.1: Restore Packages
```bash
dotnet restore Authentication_Authorization_ASP_NET_Core.sln
```

### Task 3.2: Build Solution
```bash
dotnet build Authentication_Authorization_ASP_NET_Core.sln --configuration Release
```

### Task 3.3: Validate Build Success
- Expected: 0 errors, 0 warnings (or known/accepted warnings only)
- All 15 projects should build successfully

---

## Phase 4: Post-Upgrade Verification

### Task 4.1: Smoke Test Each Project
Run each web application and verify:
- Application starts without errors
- Authentication flows work correctly
- Pages render properly

### Task 4.2: Commit Changes
```bash
git add -A
git commit -m "Upgrade solution to .NET 10.0"
```

---

## Risk Mitigation

| Risk | Probability | Impact | Mitigation |
|------|-------------|--------|------------|
| `AspNet.Security.OAuth.GitHub` not available for .NET 10 | Low | Medium | Check NuGet for latest version; may need to wait or find alternative |
| Breaking API changes in authentication packages | Low | Medium | Review release notes; patterns used are stable |
| Build failures after TFM change | Low | Low | Fix incrementally; well-understood upgrade path |

---

## Rollback Plan

If critical issues are encountered:

1. Discard all changes: `git checkout main`
2. Delete upgrade branch: `git branch -D upgrade-to-NET10`
3. Investigate specific failure before reattempting

---

## Success Criteria

- [ ] All 15 projects target .NET 10.0
- [ ] All NuGet packages updated to .NET 10 compatible versions
- [ ] Solution builds with 0 errors
- [ ] All projects can be run individually
- [ ] Authentication functionality verified in at least one project

---

## Execution Order Summary

```
┌─────────────────────────────────────────────────────────────┐
│ Phase 1: Update all 11 .csproj files (TFM change)           │
├─────────────────────────────────────────────────────────────┤
│ Phase 2: Update NuGet packages across all projects          │
├─────────────────────────────────────────────────────────────┤
│ Phase 3: dotnet restore → dotnet build → validate           │
├─────────────────────────────────────────────────────────────┤
│ Phase 4: Smoke test → commit → done                         │
└─────────────────────────────────────────────────────────────┘
```

---

## Next Steps

Ready to proceed to the **Execution** stage where these tasks will be applied to your codebase.

Type **"Start execution"** or **"Execute the plan"** to begin.
