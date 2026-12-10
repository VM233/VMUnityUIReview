using System;
using System.Collections.Generic;
using System.IO;
using static VMUnityAutomation.Editor.VmAutomationUIToolkitAuditUtility;

namespace VMUnityAutomation.Editor
{
    [VmProjectTool("uitoolkit/migrate-legacy-gradients",
        Description = "Inspect USS, TSS and UXML for Unity's retired experimental background gradient in the configured Assets scope. Apply rewrites unambiguous authored linear or radial gradients, verifies Unity import and retains the same asset GUID.",
        InputSchemaJson = InputSchema, OutputSchemaJson = OutputSchema, MutatesAssets = true,
        SideEffects = VmProjectToolSideEffect.ReadsProjectState | VmProjectToolSideEffect.WritesAssets,
        ErrorCodes = new[] { "legacy_gradient_migration_unavailable" },
        CompletionEvidence = "Each migrated source keeps its original GUID and has verified Unity importer diagnostics. Findings identify the paths, source lines and any blocked declarations.")]
    public sealed class VmUiLegacyGradientMigrationTool : IVmProjectTool
    {
        private const string InputSchema = @"{""type"":""object"",""additionalProperties"":false,""properties"":{
            ""apply"":{""type"":""boolean"",""description"":""Write eligible sources in stable Edit Mode. Defaults to preview.""},
            ""paths"":{""type"":""array"",""minItems"":1,""maxItems"":4096,""uniqueItems"":true,""items"":{""type"":""string"",""minLength"":1,""maxLength"":1024}}}}";
        private const string OutputSchema = @"{""type"":""object"",""additionalProperties"":false,
            ""required"":[""success"",""applied"",""scannedFiles"",""legacyDeclarations"",""changedFiles"",""blockedFiles"",""findings""],
            ""properties"":{""success"":{""type"":""boolean""},""applied"":{""type"":""boolean""},
            ""scannedFiles"":{""type"":""integer""},""legacyDeclarations"":{""type"":""integer""},
            ""changedFiles"":{""type"":""integer""},""blockedFiles"":{""type"":""integer""},
            ""findings"":{""type"":""array"",""maxItems"":256,""items"":{""type"":""object"",""additionalProperties"":false,
            ""required"":[""path"",""line"",""status"",""message""],""properties"":{""path"":{""type"":""string""},
            ""line"":{""type"":""integer""},""status"":{""enum"":[""pending"",""migrated"",""blocked""]},""message"":{""type"":""string""}}}}}}";

        public object Execute(Dictionary<string, object> args)
        {
            try
            {
                bool apply = GetBool(args, "apply");
                var options = VmAutomationUIToolkitAuditOptions.FromProjectSettings(
                    VmAutomationUIToolkitAuditProjectSettings.Load());
                var report = VmUiLegacyGradientMigration.Run(args.ContainsKey("paths") ? GetStringList(args, "paths") :
                    null, options, apply);
                return new Dictionary<string, object>
                {
                    { "success", report.BlockedFiles == 0 }, { "applied", apply },
                    { "scannedFiles", report.ScannedFiles }, { "legacyDeclarations", report.LegacyDeclarations },
                    { "changedFiles", report.ChangedFiles }, { "blockedFiles", report.BlockedFiles },
                    { "findings", report.Findings }
                };
            }
            catch (Exception failure) when (failure is IOException || failure is InvalidDataException ||
                                            failure is InvalidOperationException)
            {
                throw new VmProjectToolException("legacy_gradient_migration_unavailable", failure.Message);
            }
        }
    }
}
