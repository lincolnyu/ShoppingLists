# Shopping List - simplified design (2026-12-02)

Supersedes `shoppinglist-design-20261031.md`. The inventory / objective / multi-list
design has been dropped in favour of a single-page shopping list creator. The
cross-platform .NET MAUI project (`ShoppingLists`) is kept; all logic lives in
`ShoppingLists.Core` and is unit tested in `ShoppingLists.Core.Tests`.

## The page

One page, one list. Each row is an item to buy:

- checkbox (ticked = bought; the row is crossed out, not deleted)
- name
- optional remark (quantity / notes) shown under the name; no autocompletion
- delete button

Tapping a row's text loads it into the composer at the top for editing
(Add button becomes Save, plus Cancel). Bought rows are locked until unticked.

### Composer

- Name box empty: a horizontal row of rounded "chips" shows the most likely
  items (see Likelihood), best first, at most 20. Tapping a chip puts the name
  in the box, where it can still be edited.
- Typing: a popup lists every previously entered name containing the typed
  text (case-insensitive, substring at any position), ordered by
  1. position of the match (prefix matches first), then
  2. alphabetically.
  Picking one fills the box and hides the popup until the text changes again.
- Remark box: plain text, no hints.

### Bought / unbought

Ticking records a `PurchaseRecord {ItemId, Name, Date=now}`. Unticking removes
the record for that item. Deleting an item keeps its purchase records.

## Likelihood

Constants: period = 90 days, max suggestions = 20. For each distinct name
(case- and whitespace-insensitive):

- B1..Bn = purchases within the period (ascending), B0 = the purchase before B1.
- p = n / days(Bn - B0).
- L = (1 - p) ^ days(now - last purchase).
- Items are ordered by ascending L; ties by older last purchase, then name.
- Items already on the list are not suggested.

Edge cases the spec did not cover (assumptions, easy to change in
`LikelihoodRanker`):

- No B0 (every purchase is inside the period): p = (n - 1) / days(Bn - B1).
  A single purchase ever therefore gives p = 0 and L = 1 (least likely).
- No purchase within the period: p = 0, L = 1.
- Day span floored at 1 day; p capped at 1 (several purchases on one day).

## Data

JSON file `shoppinglist.json` in the app data directory:

```
Items:      [{Id, Name, Remark, IsBought, BoughtAt}]
Purchases:  [{ItemId, Name, Date}]
KnownNames: {normalised name -> last used spelling}   // autocompletion source
```

`KnownNames` includes every name ever added or edited, so items that were
added and deleted without being bought still autocomplete; only purchases
feed the likelihood ranking.

## Code map

| Project | File | Role |
|---|---|---|
| Core | `NameKey.cs` | name normalisation |
| Core | `NameMatcher.cs` | substring autocompletion ordering |
| Core | `LikelihoodRanker.cs` | likelihood formula and ordering |
| Core | `ShoppingListService.cs` | add / edit / delete / tick, suggestions, completions |
| Core | `JsonFileStore.cs` | persistence |
| App | `ViewModels/MainViewModel.cs` | page state and commands |
| App | `MainPage.xaml` | the single page |
