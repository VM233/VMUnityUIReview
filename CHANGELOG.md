# Changelog

## [0.1.43] - 2026-12-11

- Publish the focus coverage fields in the CLI contracts.
- Report every observed focus appearance change in a comparison, including changes to generated children.

## [0.1.42] - 2026-12-11

- Add an opt-in focus appearance policy for authored USS/TSS and native template controls.
- Compare focused and unfocused controls in the same normal, hover, pressed and selection state. Report error locations and audited owner and pair counts.

## [0.1.41] - 2026-12-10

- Preserve the first-open framing state of Unity 6.7 UI Builder documents when restoring temporary preview settings.

## [0.1.40] - 2026-12-10

- Report Unity's native importer messages and source locations in stylesheet and UXML audit findings.
- Use Unity's computed style reader to reject malformed gradients and qualify the inputs to native feedback checks.
- Separate the migration command's registration from its source publication owner.

## [0.1.39] - 2026-12-10

- Audit Unity import diagnostics and authored TSS alongside USS and UXML.
- Run full UXML layout checks when the shared USS/TSS graph changes.
- Migrate experimental linear and radial backgrounds to Unity 6.7 through an explicit tool or project opt-in at import.

## [0.1.38] - 2026-12-10

- Require Automation 0.7.17 for Unity 6.7 native UI Builder previews with a game theme or runtime PanelSettings.
- Check the imported theme's native priority during and after the preview.

## [0.1.37] - 2026-12-10

- Restore USS and UXML checks on Unity 6.7 using the current computed-style lifecycle and theme cascade priorities.
- Resolve gap shorthand in flex-layout and authoring checks.
- Inspect native flex spacing, stacking contexts, box shadows and gradients in player UI reviews. Check declared overlap targets with native pointer picking.
- Include native box shadows in button feedback and control skin reviews.

## [0.1.36] - 2026-12-10

- Use Automation's active Unity assembly discovery and source paths for UI Toolkit and transition reviews.

## [0.1.35] - 2026-11-28

- Report visible native empty-list placeholders in the standard player UI
  audit, including their observed text and element path. Count inspected native
  labels, including hidden ones, without imposing a wording rule on authored
  empty states.
- Cover native empty, hidden and populated lists and an empty state rebuilt
  after population.

## [0.1.34] - 2026-11-17

- Let natural-frame callers declare monotonic progress toward a destination.
  Reject backward detours and endpoint overshoot even when timing, settlement
  and intermediate-frame checks pass. Keep existing tolerances and budgets.
- Retain forward/reverse destination controls and the original warm detour as
  independent regression witnesses.

## [0.1.33] - 2026-11-17

- Keep nonfinite pre-layout boxes unpainted in shared visible-bounds measurements.
  Canonicalize empty intersections so a second native clip cannot revive a
  disjoint rectangle. Full presentation review still rejects nonfinite layout.
- Cover actual pending/settled native layout and disjoint clipping alongside
  the existing partial, zero-height and restored-clip controls.

## [0.1.32] - 2026-11-17

- Check declared action groups and closed, reviewed text composition through the existing experience audit. Fresh domain contracts reject orphaned/incorrectly ranked actions and reintroduced redundant captions without inferring purpose from translated words.
- Count actual checks, bound all content visits, and retain visible/hidden/reused and misplaced/correct-group native controls. Manual semantic and visual review remains required.

## [0.1.31] - 2026-11-16

- Admit automatic authoring audits only in stable Edit Mode, retaining imports observed during Play Mode.
- Retire invalidated native work without publishing its incomplete automatic findings. Requeue its source paths for a fresh authoring product; explicit command cancellations retain their failure report.
- Cover the real project-change retirement path and retain import, unchanged-source, enable-state and prefab impact regressions.

## [0.1.30] - 2026-11-16

- Determine movement from the complete witnessed path. A transient opacity/position change returning to its baseline no longer fails as empty coverage merely because its endpoints agree.
- Reuse bounded per-sample distances for intermediate and settlement checks. The recorded opacity-cycle counterexample passes; stationary coverage, direct snaps, ordering, publication and timing controls remain required.

## [0.1.29] - 2026-11-16

- Distinguish an initial input baseline from completed native paints in transition witnesses. The baseline and first paint may retain the same actual frame number; repeated completed paints, later baselines, backwards frames and unknown phases remain invalid.
- Keep the existing motion, publication, settlement, time and pixel checks unchanged. Phase fixtures retain the original duplicate-frame counterexample; native host input-to-paint scheduling remains separately required.

## [0.1.28] - 2026-11-15

- Expose the experience audit's existing native VisibleBounds product so frame
  continuity and input observers share actual USS/ancestor clipping semantics.
- Cover partial, zero-height and restored native clipping. The raw element
  rectangle remains an explicit failing control for visible-area consumers.

## [0.1.27] - 2026-11-15

- Publish glyph findings through the native structured report contract, retaining every failing source identity.
- Retain actual strip centers alongside measured widths so a host can check native painted ink at the same geometric witnesses. Mesh measurements alone do not qualify rendering.

## [0.1.26] - 2026-11-15

- Capture imported and CPU-discarded glyphs through a disposable native Editor mesh snapshot. Preserve authored pen endpoint/side UV roles and measure actual parallel geometry, independently of pigment, triangle order and stroke length.
- Report missing pen coverage with the actual glyph identity; reject incomplete directional strips. Retain reordered, short-stroke, CPU-discarded and original thin/thick controls.

## [0.1.25] - 2026-11-15

- Measure the first physical geometry response separately from prompt fading/publication. Missing response timings remain explicit null values in structured reports.
- Count all glyph pen violations while bounding findings to one exact normalized range per glyph; do not count a rich-text heading as an additional flat content line.

## [0.1.24] - 2026-11-15

- Reject flat authored/runtime multiline information blocks through the existing UXML and experience audits, with explicit nonzero composition coverage. Expose a bounded shared concrete-reason check to source-localization consumers.
- Add native-frame response witnesses separating publication, actual visible onset and settlement, plus repeated-return destination consistency. Retain the original delayed, hidden, stale-launcher and alternating-return controls; hosts still own actual input and domain/paint evidence.
- Measure actual native mesh strip widths against each icon family's normalized canvas/pen contract, retaining thin/thick geometry controls and rejecting empty coverage.

## [0.1.23] - 2026-11-15

- Measure enabled Button text and boundary contrast on native resolved flat surfaces across normal, hover, focus, press and release. Reject unreadable text and a hover/press that loses a previously distinct boundary against its actual host, including alpha composition.
- Report measured and unmeasured coverage explicitly; textures, opacity and overpaint still require pixel review. Keep original white-on-white and near-white failure controls beside readable dark, bordered, alpha and disabled controls.

## [0.1.22] - 2026-11-15

- Run complete work-context authoring coverage through the existing cooperative native-work owner, yielding between Prefabs/documents with the same per-slice limits and cancellation cleanup.

## [0.1.21] - 2026-11-15

- Exercise the discovery boundary through the existing feedback-work factory and its real cleanup lifecycle.

## [0.1.20] - 2026-11-15

- Separate bounded asset-dependency discovery from the first native control observation slice without increasing its sample, query or time limits. Retain a native boundary counterexample.

## [0.1.19] - 2026-11-15

- Treat an intentionally stationary surface as settled from the first frame; retain strict moving-surface coverage and reject nonfinite budgets.

## [0.1.18] - 2026-11-14

- Review declared equal-width peers through their native content container and report nonzero comparison coverage.
- Add bounded natural-frame transition witnesses separating immediate content publication, position continuity and settlement, with original wait/snap counterexamples.

## [0.1.17] - 2026-11-14

- Separate authored collision/touch footprints from native glyph-size expectations.
  Require both dimensions explicitly; narrow artwork can share a readable marker
  target without weakening size or distant-member checks. Add matched fixtures.

## [0.1.16] - 2026-11-14

- Add a Player-compatible projected-marker audit and a read-only official CLI
  facade. Capture domain eligibility separately from native mesh bounds and exact
  memberships; reject missing glyphs, screen-size drift, displaced anchors,
  distant/unknown/duplicate members, incorrect counts and empty coverage.
- Add bounded native mesh projection and matched positive/negative fixtures.
  Reports retain source/frame context and the complete observed snapshot;
  geometry does not replace pixel or motion acceptance.

## [0.1.15] - 2026-11-14

- Keep the work-context producer interface and binding value in separate source
  files so package adoption passes the shared one-type-per-file policy.

## [0.1.14] - 2026-11-14

- Run Button-only review through the same bounded native observation continuation
  as control-skin review. Report the per-control budget explicitly; retain complete
  states, global sample/query limits and cancellation/source-retirement contracts.

## [0.1.13] - 2026-11-14

- Add optional native Prefab work-context ownership review to the existing UXML
  layout/import gate. Match actual serialized UI producers and template targets,
  require their real navigated activity pages and reject unrelated functions
  sharing a page. Preserve explicit coverage and mixed-work negative controls.

## [0.1.12] - 2026-11-14

- Add fixed native Profiler markers for feedback work, host preparation,
  structural matching, state/style updates and paint reads, including failures.
  Keep markers within synchronous calls, with original scope and budgets intact.

## [0.1.11] - 2026-11-14

- Resolve generated slider inputs and draggers even when native Scroller removes
  its field root class. Retain deliberate root-owned custom fields and verify
  the class-stripped slider's actual hovered dragger in the native regression.

## [0.1.10] - 2026-11-14

- Exercise field input focus independently of the root, including hovered and
  pressed combinations. Retain root focus, boolean values and native budget caps.
  Catch generated Foldout arrows and captions overridden only after real clicks.

## [0.1.9] - 2026-11-14

- Distinguish the native USS importer's embedded Unity theme copies from
  project-authored styles and resources. Read UXML inline rules as well as IStyle.
- Review native field owners, both boolean values, generated inputs and custom
  root-owned fields. Keep inputless focusable containers outside field mutation.
- Reuse declaration provenance only for the same element and unchanged native
  matching-rules hash within one host. Verify enabled/disabled/return against
  uncached native attribution; use supported native pseudo classes in fixtures.
- With control-skin review enabled, continue complete native control observations
  between Editor updates for CLI, menu and automatic review. Retain all fields,
  states and total sample/query/declaration caps; publish only after retirement.
  Cancel incomplete work on source/domain changes, compilation, Play Mode,
  shutdown or timeout. Preserve Button-only execution and request-wide budget.

## [0.1.8] - 2026-11-14

- Preserve shared ancestor pseudo states across native feedback samples, with
  a real ancestor-resolution regression control; keep all coverage and budgets.

- Add the project-wide `rules.rejectDefaultControlAppearance` gate to native
  authored UI and current attached runtime resource review. Attribute actual
  paint to Unity's ordered style records, including generated parts, inherited
  and inline sources, boolean values, interaction and disabled states.
- Reject default-theme paint and built-in resources as errors even when a
  control has a skin class. Keep art, composition and runtime input acceptance
  separate, and report native capability/budget gaps as incomplete coverage.
- Retain raw Foldout, marker-only, partial checked-state, inline, inherited and
  project-paint controls beside the existing effective Button feedback suite.

## [0.1.7] - 2026-11-14

- Reuse the existing zero-border negative-control baseline in the structural
  scope fixture. A background override alone still permits the default theme's
  real hover border, so it cannot assert that both hover and press are absent.
  Keep the same required scope identities, query count and missing-state verdicts.

## [0.1.6] - 2026-11-14

- Replace the rejected current-state extractor with immutable structural selector
  projections evaluated by Unity's UQuery matcher. Preserve IDs, classes, types
  and parent relationships while removing pseudo restrictions only for scope.
- Index and deduplicate structural candidates once per request. Keep all real
  five-state paint verdicts and existing observation budgets; qualify conditional
  parent, state-only, disabled and overridden-feedback controls.

## [0.1.5] - 2026-11-14

- Introduced an imported-rule scope candidate on Unity 6000.6+. Native state-only
  qualification rejected it: current-state extraction omits inactive pseudo rules.
  The candidate is replaced in0.1.6; it did not qualify the original USS request.
- Preserve whole-template coverage for UXML and theme changes, the earlier-engine
  contract and all five-state paint verdicts and observation budgets. Report native
  match-query and unaffected-control counts; reject incomplete native capability.
- Qualify scope with native state-only, ancestor, descendant, unrelated, disabled
  and overridden-feedback controls alongside the existing cascade controls.

## [0.1.4] - 2026-11-14

- Exclude Unity object names and their prefab-variant overrides from the
  automatic prefab-to-UXML impact check. Gameplay objects named like an element
  no longer trigger unrelated full-layout audits. Serialized element paths,
  arbitrary binding fields, UXML GUID references and binding removal still count.
- Cover matching quoted/unquoted names, variant overrides, real binding controls
  and native prefab import/change/removal in the existing import fixture.

## [0.1.3] - 2026-11-13

- Include the five captured native root scales with failed Button feedback, so
  callers can distinguish a cascade failure from authored transform intent.
- Preserve UXML/USS diagnostic parity and qualify scale-only and inline override
  controls without changing feedback verdicts, native calls or budget gates.

## [0.1.2] - 2026-11-13

- Recognize proven named template-instance style variants before suggesting
  inline styles that would prevent those native overrides.
- Retain ordinary single-consumer geometry, unrelated ancestor, redundancy and
  native Button feedback checks; bound the per-audit provenance index.
- Cover ID/class targets and matched non-template, invariant and all-instance
  negative controls in the public USS self-test.

## [0.1.1] - 2026-11-12

- Require Automation 0.7.1's provider-owned profile validation.
- Read native computed border widths before layout; do not mistake unlaid-out
  resolved widths for zero-width styling. Retain real border-feedback and
  nonpainting zero-width negative controls.
- Reuse the existing unique native Type resolver for importer fixtures, including
  assemblies forwarding the same Type identity.

## [0.1.0] - 2026-11-12

- Extract UI authoring audits, import coordination, runtime experience core,
  style-reference review, transition analysis, UI Builder review and UI repair
  from VM Unity Automation 0.6.431. Preserve source asset GUIDs and established
  command identities with one provider and one implementation.
- Reject missing or cascade-blocked enabled Button hover and pressed feedback
  as errors. Resolve real imported themes/templates in an isolated native
  style panel; distinguish persistent focus from pressing and verify release.
- Include bounded coverage, incomplete-scope errors, native default-theme and
  negative controls. Automatic import reviews are enabled by default; explicit
  project policy remains visible in their status.
- Preserve UXML error severity through the public typed audit facade.
