---
name: mycelium-bloom
description: Write, test and self-review code in the Mycelium Bloom repository (Blazor Server, MVVM with ReactiveUI and DynamicData, BlazorBlueprint, ErrorOr, bUnit). Use before writing or changing a component, ViewModel, service, stylesheet, JS module or test in mycelium-bloom, and before handing a change over for commit.
---

# Mycelium Bloom

Bloom keeps its binding rules in three files at the repository root. This skill makes sure they are read, applies the rules reviewers flag most often, and checks the pending diff before the change is handed over.

## Instructions

### 1. Read the repository rules first

Read, in the current session and before writing code:

- `CLAUDE.md` — architecture, MVVM and ReactiveUI, C# first, styling, workflow.
- `DEVELOPMENT_STANDARDS.md` — the org-wide C# conventions (same file as SysML2.NET and Fabric).
- `TESTING.md` — before touching any test.

Where this skill and those files disagree, the repository files win.

### 2. Apply the rules reviewers flag most

- **The ViewModel does the work; the view binds and navigates.** State, commands, `CanX` enable rules (from `Command.CanExecute`), `IsBusy` (from `Command.IsExecuting`), `Errors` and navigation targets live in the ViewModel, which is tested without bUnit. A table row binds a row ViewModel with its text and links; a context shared by a page and its header is opened once by the page into a scoped ViewModel.
- **No `NavigationManager`, `IJSRuntime`, focus, clipboard or toast in a ViewModel.** The component navigates; the ViewModel exposes the target or raises an `Interaction`.
- **Search, filters, sort and paging belong to the view.** A list ViewModel holds the rows (DynamicData `SourceList`), the CRUD commands, `IsBusy` and `Errors`; services return the whole list.
- **Every subscription and command is disposed** through `DisposableViewModel.Disposables`; every command handles `ThrownExceptions`.
- **SDK first:** code a console client would also need goes to the Mycelium SDK, not to Bloom. Use SDK POCO types and enums, never Bloom copies.
- **`ErrorOr` with the shared `ErrorCodes`**; an expected refusal is an error, never an exception.
- **C# first, JavaScript last.** JS only where the browser leaves no choice, configured from C#, documented with JSDoc and tested.
- **BlazorBlueprint components, styled only with tokens of the `Mycelium.Design.Bloom` package.** No literal colour, size, spacing or radius, no `!important`.
- **As few comments as possible:** no `//`, `@* *@` or `/* */`; XML docs on every production member, no `<inheritdoc />`.
- **Tests:** Moq mocks (strict on `ErrorOr` services), no stubs, `Assert.That` only, `Assert.EnterMultipleScope` around two or more asserts, `[TestCase]` over states, bUnit context held by the fixture, elements found by component type, role or text, never by CSS class.

### 3. Check the pending diff

Run the mechanical check on the lines the change adds (working tree against the base branch):

```bash
dotnet run "${CLAUDE_SKILL_DIR}/mycelium-bloom.cs" <path-to-repository> [base-branch]
```

`base-branch` defaults to `origin/development`. Every `[ERROR]` is fixed before handing over; every `[WARN]` is fixed or explained. The exit code is `1` when an error is left. The check reads text, not code: it cannot judge a missing test, a misplaced rule or a weak name, so read the diff with `references/self-review.md` afterwards.

### 4. Run the repository gate

Run the Build & Test commands of the repository `CLAUDE.md` (Release build with 0 warnings, tests, style and token checks, JS coverage) and report the commands with their real results. Do not commit or push unless the user asks.
