# UI Toolkit authoring audits

The UXML audit includes [navigation and field structure](ui-interaction-structure.md)
for declared task scopes. This adds duplicate-owner/target, context, adjacency,
selection and compact-field checks to the same CLI and automatic import owner;
its explicit coverage does not certify callback effects or runtime drawing.

Enabled authored Buttons use the [native feedback gate](button-feedback.md).
Missing or overridden hover/press states are errors, including opaque text
buttons. That reference owns the native method, coverage and current cost ledger.

Native control skins also require [native hierarchy inspection](https://github.com/VM233/VMUnityAutomation/blob/main/Documentation~/uitoolkit-native-hierarchy.md).

Discover the current `uitoolkit/audit-uxml-layout` and
`uitoolkit/audit-uss-styles` contracts through `vm_catalog_get`. Pass the exact
edited files as `paths`, include their authoring and runtime consumer roots,
and use `runSelfTests=true` for a release gate. A finding at either warning or
error severity makes `passed=false`; inspect the structured `kind`, location,
and message rather than treating command transport success as an audit pass.

## Flex spacing on Unity 6.7

The initial-style comparison follows the Unity 6.7 style updater, which applies
declarations directly before comparison. The legacy finalization step is used
on Unity versions whose computed-style contract requires it. Native feedback
previews keep the imported theme's Unity 6.7 cascade tier. Paint attribution
uses Unity's built-in stylesheet tier to identify engine styles.

For static layout proofs, resolve `gap` into `row-gap` and `column-gap` in
declaration order before matching authoring styles. Either axis can override
the shorthand later. Flex shrink checks include the resulting spacing between
participating children. Unknown variable values and wrapped dimensions remain
outside the static size proof. A native box shadow is treated as an authored
painted box during layout review. The normal import audit and explicit CLI
review use the same checks.

## Compound selectors

Compound selectors retain every class and name token, including those following
a type. As required by Unity's [multiple-selector contract](https://docs.unity.com/en-us/engine/6000.5/manual/uitoolkits/uielements/uie-uss/selectors/multiple),
all of these conditions must match before a stylesheet declaration can establish
an element's default. A state-qualified rule is not the default of a control
without that state class. The same tokenization preserves layout-variant and
name-reference evidence. The existing selector/rule/element traversal, source
order and invocation-owned indexes remain unchanged. Eight focused in-memory
controls add no asset scan, retained state or new Unity calls.

## Localized player text

Projects can enable `rules.uxmlLocalizedText` in the audit configuration.
The import audit then rejects letter-bearing authored `text`, `label`, `tooltip`
and input `value` literals without a binding or an explicit text owner. This
includes single-word titles such as `CONSOLE`; command-looking text receives no
implicit exemption. Numbers and standalone symbols remain invariant.

Use an adjacent `uxml-layout-audit: allow-locale-invariant <reason>` comment for
deliberate protocol tokens, identifiers or names that are identical in every
Locale. It applies only to that element. An adjacent
`uxml-layout-audit: allow-runtime-text <owner and replacement event>` declares
runtime text ownership for that element. Existing reasoned
`ui-builder-preview: runtime-replaced <owner>` markers cover their generated
preview subtree. None of these markers permits a blank Label or a literal
fallback beside a binding. Runtime owners still need translated message
products, Locale refresh and their own format/translation validation.

Static Cost Ledger: the new check visits each XML node once with recursive
parent frames and inherited preview ownership. Four fixed attribute probes per element
and a single pass over each literal cost O(nodes + literal characters), with
O(depth) traversal storage and at most the existing report issue limit in
retained findings. No AssetDatabase, reflection, ancestor search or additional
file scan is added. The BattleIdle witness has 920 elements in its five panel
hosts, at most 3,680 attribute probes; each standalone regression uses at most
8 elements and 4 audited attributes per element. The linear traversal and
bounded retained output pass the main-thread audit budget.

Serialized reference roots include actual Prefab and asset consumers. Their
scalar and quoted names are indexed with a line-bounded, allocation-free range
scan against the UXML definition trie; long font and rig blobs remain in the
scope without regex candidate materialization. See the [reference scan ledger](
uitoolkit-reference-scan.md) for the exact witness and native acceptance.

An authored `enabled="false"` element can receive disabled theme opacity.
An inline `opacity: 1` on that element or a descendant may preserve the
intended appearance of read-only content, so the initial-style redundancy
check does not recommend removing it solely because one is the engine default.

The USS cascade audit follows the same component boundary: engine initial
values are not the rendered baseline of controls with implicit classes. A
Button or Toggle can receive opaque backgrounds and nonzero spacing from
Unity's runtime theme. Keep resets unless the indexed stylesheet cascade
proves that removing them preserves the winning value. An explicitly indexed
duplicate still reports normally, including on those controls.

Static Cost Ledger for this boundary: production adds one constant-time
implicit-class count check to the existing declaration/consumer traversal;
it adds no scans, reflected construction, allocations or synchronization.
The regression fixture has 10 elements, 10 loaded rules and 15 audited
declarations: at most 150 element visits and 3000 rule comparisons across
the existing current/removed-rule resolutions, plus 10 initial-style checks.
All work remains on the audit thread, uses the existing invocation-owned
index, and introduces no cache or retained state. Budget: unchanged
production traversal, fewer initial-style checks; pass.

## Automatic audit scheduling

The automatic audit coordinator consumes Unity's imported and moved asset
notifications and observes configuration once per second. An import adopts the
current configuration before queueing its paths. When no imported asset changes
are pending, an Editor update does not read or parse configuration again.
Notifications remain queued until the existing audit owner consumes them,
including imports published just after an idle update. Theme graph changes
retain their full audit. See [import observation](uitoolkit-import-observation.md)
for the observation boundary and native regression.

## Default theme imports

`duplicate-theme-stylesheet` is an error when a UXML `<Style>` loads a USS
already imported by the project default `.tss`, including through nested
`@import` statements. Keep the shared style in the theme or in the UXML, with
one owner for each loaded stylesheet. The automatic audit checks the full UXML
contract for changed UXML files and rechecks the theme stylesheet graph when a
USS or `.tss` changes. Open an edited USS in its actual host UXML in UI Builder
and check the Console as part of visual validation.

## Required UI Builder previews

The UXML layout audit automatically links each UI Prefab's `UIDocument` to its
serialized entry/template generators, slot distributors, and RenderTexture
targets. It reports `missing-generated-ui-builder-preview` when a visible
generated host has no meaningful authored text or imported image (or no
imported image for image targets). It follows entry template references, so an
empty `Instance` and a generic `Label` placeholder do not satisfy the check.
`unresolved-generated-ui-builder-preview-image` reports preview image URLs whose
GUID and file ID do not resolve to an imported Sprite or Texture2D.
It skips hosts hidden by an authored `display: none` ancestor. This discovery
does not require a per-page container list, a UXML marker, or an existing
preview sample. The automatic audit runs after UXML and UI Prefab imports;
Prefab changes rescan all indexed UXML documents because they can change the
set of generated hosts.

Keep runtime-replaced samples in the actual host UXML and verify that the
producer clears them before binding live data. Open the host in UI Builder to
confirm the sample has a nonzero visible area; the static audit also checks
that authored preview images resolve to imported image objects.

For layout acceptance, call `uitoolkit/builder-preview` on that host and inspect
`preview.previewTextOverlapCount` as well as the overall `success`. Text in one
vertical preview entry crossing into the next entry fails the command and
returns element paths in `preview.previewTextOverlaps`. Canvas fit measures a
`ScrollView` by its visible viewport; content beyond that viewport belongs to
the scroll area and does not require a taller UI Builder canvas. A nonempty
static preview audit does not establish that its entries fit visually.

Builder preview changes the Editor view and can write a screenshot; it requires
the exact connected project binding even when `capture=false`. The host
`uxmlPath` is required. `captureMode` selects `screen` (the default), `auto`,
`print-window`, or `view` through the screenshot owner. `view` reads the
selected native Editor view's render surface and excludes OS chrome.
Desktop capture requires verified
foreground access to the actual UI Builder native window. If the operating
system blocks that access, the public failure preserves
`target_window_unverified`, the original message and screenshot geometry.
An explicitly selected PrintWindow capture uses the verified native host.
It does not recapture another surface after a failure.

`visualAnalysis.documentVisuallyBlank` is nullable. A failed capture, missing or
undecodable PNG, unavailable preview elements, or inconclusive pixel analysis
returns null with `conclusive=false`. Only observed conclusive pixels report
true or false. Inspect the domain error and visual evidence independently from
the structural readiness and canvas-fit fields.
The static UXML audit does not declare `flex-shrink` on direct `ScrollView`
content redundant: authored styles can constrain that content, and only the
opened host's resolved layout establishes whether it can shrink.

Mark a host container whose design preview must display images with a comment
immediately before it:

```xml
<!-- ui-builder-preview: runtime-replaced required-images=1 by CreaturePreviewModifier.OnInitialize -->
<ui:VisualElement name="CreaturePreview">
    <ui:VisualElement class="ui-builder-preview-content"
        style="background-image: url(&quot;project://database/Assets/...&quot;);"/>
</ui:VisualElement>
```

`required-images` is a positive count of preview descendants with the exact
`ui-builder-preview-content` class and an inline `background-image: url(...)`.
`missing-ui-builder-preview-image` is an error if the following element is
absent or its count is too low. The count is deliberately about authored
images; inspect the actual UI Builder host to confirm assets resolve and remain
visible. The runtime owner named in the marker must clear preview elements
before binding authoritative content. Ordinary decoration and runtime images
do not satisfy this design-time contract.

For a stricter sample-count requirement beyond automatic host discovery, add
an independent project setting:

```json
"requiredBuilderPreviews": [
  {
    "path": "Assets/UI/Creature Details.uxml",
    "elementName": "CreaturePreview",
    "minImages": 1
  }
]
```

Place it in `ProjectSettings/VMUnityAutomationUIToolkitAudit.json`. The UXML
audit and automatic imported-asset audit then require exactly one named target
in that file and at least `minImages` authored preview images beneath it. A
missing target fails with `missing-ui-builder-preview-target`; missing images
fail with `missing-ui-builder-preview-image`. The configured requirement is
checked even when its UXML comment is removed.

Text generated at runtime needs its own design-time samples. Put each sample
inside an element with the exact `ui-builder-preview-content` class. A sample
counts as one text entry when it contains a `Label` with authored nonblank
`text`, or a template `Instance` with a nonblank `text` AttributeOverride. For
example, a property list can preview its actual row template:

```xml
<!-- ui-builder-preview: runtime-replaced required-text-entries=1 by DetailsPanel.OnGenerateVisualElement -->
<ui:VisualElement name="Properties">
    <ui:Instance template="PropertyRow" class="ui-builder-preview-content">
        <AttributeOverrides element-name="Title" text="Health"/>
        <AttributeOverrides element-name="Content" text="20/20"/>
    </ui:Instance>
</ui:VisualElement>
```

Set `minTextEntries` on the same `requiredBuilderPreviews` target to keep the
requirement independent of the inline marker. Both `minImages` and
`minTextEntries` may be present, and at least one must be positive.
`missing-ui-builder-preview-text-entry` reports an empty or incomplete list;
an empty template instance does not count. The named runtime owner must remove
these sample elements before it creates real entries. Inspect the opened host
in UI Builder to confirm template styles, localization, and visibility.

## Shared text fonts

`shared-font-definition-reset` is an error when a USS rule resets
`-unity-font-definition` to `none` or `initial` on an authored text element and
another loaded rule supplies a concrete font. Remove the reset to inherit the
shared font, or assign an explicit replacement font asset. The audit follows
the winning USS declaration and ignores an element with an inline font override.
Compound selectors are matched against all of their class and ID tokens.

## Programmatic visibility

`programmatic-display-class` is an error when a USS class exists solely to
switch `display`. This includes authored `hidden`/`visible` and `show-*`/`hide-*`
classes, plus classes referenced by runtime class APIs that own no other style.
Author the initial `display` on the UXML element and set that element's
`style.display` from its runtime owner. A state class that also owns visual
properties, such as selection color and size, remains a valid style contract.

## Button pointer feedback

`missing-button-press-feedback` reports any authored `Button` with visible
custom `:hover` styling but no distinct visible `:active` styling. This also
covers opaque text buttons such as pagination arrows. Buttons with no custom
hover styling can use their Unity theme states.

`missing-composite-button-feedback` reports a transparent `Button` with no
own text and at least one visual child when its UXML has no distinct visible
`:hover` or `:active` style. Both pointer states need their own feedback.
The audit does not count a declaration that repeats the normal state, repeats
the hover state for `:active`, or is overridden by an inline declaration.
Use a property such as `opacity` for hover and `scale` for press when the
button's background is authored inline.

## Panel UXML boundaries

`nested-ui-panel-uxml` is an error when a UXML used as a prefab UIDocument
imports another UIDocument panel's UXML. The audit follows template imports
through reusable UXML files, including unused declarations, so an intermediate
template does not hide a cross-panel reference. Reusable card and entry
templates remain valid. Give each panel its own UIDocument and use the panel
manager to open it. This project boundary check runs across indexed panel roots
even when `paths` narrows the other layout checks.

## Content-sized labels

`fixed-content-label-height` reports a positive pixel `height` on an authored
`Label` in normal flow when the label has no independent visual, clipping, or
interaction box. It examines inline declarations and authored USS. Localized,
runtime-bound, and invariant text all need room to determine their own height.

Remove `height` for natural sizing. Use margin or padding for spacing, or
`min-height` if the text must be able to grow beyond a minimum. A measured fixed
visual, clipping, or interaction region may be documented immediately before
the label with a reasoned suppression:

```xml
<!-- uxml-layout-audit: allow-fixed-content-label-height Fixed interaction region measured against the artwork. -->
<ui:Label name="ArtworkCaption" style="height: 38px;" />
```

The route does not flag absolute-positioned overlay labels or labels with an
authored visual or clipping box. The suppression appears in the report when
`includeSuppressed=true`.

## Unity 6.7 style adoption

The Unity stylesheet and UXML layout gates include the native import log with
its available source locations, authored theme stylesheets, and the legacy
background-gradient declaration. The asset-import coordinator republishes UXML
layout checks when the shared stylesheet graph changes. A stylesheet can change
layout owned by another document through its theme, imports, or a shared layout
class.

Unity's computed style reader qualifies literal gradient declarations for the
audit and migration. Gradient expressions that depend on panel variables
require a source check in that panel before migration. Native feedback
checks use hosts with qualified source and theme dependencies.

`uitoolkit/migrate-legacy-gradients` reads the configured authoring scope. It
reports the original declaration location in a dry run and applies the same edit
that the optional `automaticAudit.migrateLegacyGradients` import setting uses.

### Focus appearance

Enable `rules.rejectFocusAppearance` to reject focus-dependent USS and TSS selectors
in the stylesheet audit and its automatic import path. The rule covers focus,
focus-visible and focus-within inside chained, grouped, negated and descendant
selectors. Reports include the stylesheet, source line and selector. The rule
does not accept per-selector suppressions.

Set `focusStyleRoots` to scan owned styles outside the main authoring roots.
This field defaults to `assetRoots`. The same `excludePaths` apply to both.
Explicitly targeted runs check the requested stylesheet paths within this
scope. The existing `automaticAudit.ussSingleUseStyles` switch controls
automatic stylesheet findings.

The USS and UXML audits also clone the authored layout hosts with their imported
theme and compare resolved focus appearance with the pointer held in the
same normal, hovered or pressed state. The pass includes focusable Labels,
Buttons and generated field inputs, and samples both values for boolean fields
and selection Buttons. It reports the focus owner, changed sampled properties, and
the number of owners and paired samples. Runtime-only screens and C# event
effects still need a player-path test. Caret and text selection are input behavior.
Only a legacy linear or radial background gradient with an unambiguous owner
is eligible. A coexisting background image or an unresolved legacy value
produces a finding for the author. The editor uses the same asset identity and
native importer for publication and verifies the result before reporting an edit.

### Static cost ledger

The migration admits at most 4,096 source files, 512 KiB per source and 16 MiB
of source bytes per request. It walks each source and its declarations once for
each property check, produces at most 256 findings and applies at most 32
changed files in one batch. Each candidate uses one transient native style read.
Asset publications occur on the Editor thread with one synchronous Unity import
per changed asset. A rejected asset reimports its original bytes
once. The plan holds the original and replacement bytes of changed files and
the source mapping of one current UXML attribute. Import-triggered layout
checks reuse the existing coalesced batch and native feedback owner.
