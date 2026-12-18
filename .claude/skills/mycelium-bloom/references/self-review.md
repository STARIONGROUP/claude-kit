# Bloom self-review

Read the diff as a reviewer would, after the mechanical check. Each line is a question; a "no" is fixed before the change is handed over.

## ViewModels

- Is every enable rule a `CanX` property fed by the command's `CanExecute`, and nowhere restated in markup?
- Is `IsBusy` fed by `IsExecuting`, with no hand-set loading flag?
- Does every command subscribe `ThrownExceptions` and leave the ViewModel idle and coherent, cancellation included?
- Are all subscriptions and commands in `Disposables`?
- Are errors shown in two places exposed as two lists by the ViewModel, not split in code-behind?
- Does a navigation target come from ViewModel state rather than from re-parsed user input?
- Does a table row bind a row ViewModel that holds its text (one `now`, invariant culture) and its links, with no `TimeProvider` or `Humanize` in the page?
- Is a context shared by a page and its header opened once by the page into a scoped ViewModel that the header only reads?
- Does the ViewModel catch what `Execute().ToTask()` would rethrow, and does a return address carry every parameter the page needs?
- Does a list ViewModel hold only rows, commands, `IsBusy` and `Errors` (no search text, filter, sort, page or display text)?
- Is a created item added to the existing source list instead of reloading the list?
- Is the constructor at seven parameters or fewer?

## Components

- Does the component only bind, handle events and navigate?
- Is an event bound to a component handler that calls the ViewModel?
- Is there no manual `StateHasChanged`?
- Does an unknown or forbidden page context call `NavigationManager.NotFound()` during initialisation?
- Does a closed dialog return the focus to a stable element?
- Is the page rebuilt when its route parameter changes?
- Is a shared component extracted before its second copy, and does a change to it stay additive and tested?

## Screen states

- Are loading, empty, error and ready states all reachable and shown?
- Is a field refusal kept until that field changes, with the focus on the field?
- Does a multi-part save report each part?
- Is one capability property the gate of every entry point to an action?
- Does a lazy list reset when its context changes?

## Services and data

- Would a console client need this code? If so, it belongs in the SDK.
- Does the service return `ErrorOr`, never throw for an expected refusal, and never turn a failure into an empty list?
- Does the service avoid counts, totals, filters and paging?
- Are SDK POCO types and enums used, with no Bloom copy?
- Do deployment values come from configuration (options class, `appsettings.json`, environment variable override)?

## Styling and JavaScript

- Is every style value a token of the `Mycelium.Design.Bloom` package, applied through a scoped class?
- Is the rendering measured against the design, and is every gap no token can close reported?
- Is each JS line needed because C# cannot do it, configured from C#, documented and tested?

## Tests

- Does each new ViewModel and service have its fixture, covering both outcomes of every rule?
- Does each new component have two or three branch-driven tests, and no test of text, CSS or library behaviour?
- Does a regression test fail without its fix?
- Is new code covered at 80 percent, modified lines included?

## Hand-over

- Is the diff small enough to review line by line, and limited to one concern?
- Is every gap noticed on the way written as an issue rather than coded here?
- Are licences checked for any new package or shipped third-party file?
