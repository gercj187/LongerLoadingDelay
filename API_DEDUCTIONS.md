# LongerLoadingDelay – Deduction API (v1)

Other mods can add percentage deductions to a job's payout.
LongerLoadingDelay then:

- reduces base payment **and** time bonus (via `Job.GetBasePaymentForTheJob`),
- shows the deduction in the **job report** (payment page, own line),
- stores it in the savegame and cleans it up after the job is finished.

## API

```csharp
namespace LongerLoadingDelay
{
    public static class DeductionApi
    {
        public const int ApiVersion = 1;
        public static bool  IsActive { get; }   // LLD loaded and enabled
        public static bool  SetPercent(string jobId, string source, float percent, string label);
        public static void  Remove(string jobId, string source);
        public static float GetTotalPercent(string jobId);
    }
}
```

| Parameter | Meaning |
|---|---|
| `jobId`   | `Job.ID`, e.g. `"HB-SL-98"` |
| `source`  | unique key of your mod, e.g. `"MyMod.CargoDamage"` – same key overwrites |
| `percent` | 0..100 % of base + bonus; several deductions add up (max. 100 %). `0` removes it |
| `label`   | text shown in the report (already localized), e.g. `"Cargo damage"` |

Returns `false` if LongerLoadingDelay is disabled. Nothing is deducted then, so your mod can handle the payout itself.

Set the deduction **before the job is turned in** (the payout is calculated at that moment).

## Optional dependency (no reference needed)

Copy this class into your mod. It works whether LongerLoadingDelay is installed or not:

```csharp
using System;
using System.Reflection;
using UnityModManagerNet;

public static class LLDDeductions
{
    private static bool resolved;
    private static MethodInfo? setPercent, remove;

    private static void Resolve()
    {
        if (resolved) return;

        var mod = UnityModManager.FindMod("LongerLoadingDelay");
        if (mod != null && mod.Assembly == null) return;   // installed but not loaded yet → try again later
        resolved = true;

        var type = mod?.Assembly?.GetType("LongerLoadingDelay.DeductionApi");
        if (type == null) return;

        setPercent = type.GetMethod("SetPercent", new[] { typeof(string), typeof(string), typeof(float), typeof(string) });
        remove     = type.GetMethod("Remove",     new[] { typeof(string), typeof(string) });
    }

    /// true = LongerLoadingDelay applies the deduction and shows it in the report
    public static bool Set(string jobId, string source, float percent, string label)
    {
        Resolve();
        if (setPercent == null) return false;
        try { return (bool)setPercent.Invoke(null, new object[] { jobId, source, percent, label }); }
        catch (Exception) { return false; }
    }

    public static void Remove(string jobId, string source)
    {
        Resolve();
        try { remove?.Invoke(null, new object[] { jobId, source }); }
        catch (Exception) { }
    }
}
```

Example:

```csharp
if (!LLDDeductions.Set(job.ID, "MyMod.CargoDamage", 7.5f, "Cargo damage"))
{
    // LongerLoadingDelay missing or disabled → apply your own reduction
}
```

Note: `UnityModManager.FindMod` is used on purpose instead of `AccessTools.TypeByName` – it does not write log spam when the mod is not installed.

## Report display

- one deduction → `Cargo damage (-7.5 %)`
- several       → `Deductions: track -10 %, Cargo damage -7.5 %`

Base and bonus are shown unreduced, the deduction line shows the total amount in red, TOTAL = paid amount.
