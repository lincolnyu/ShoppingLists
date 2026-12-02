# ShoppingLists

A simple cross-platform (.NET MAUI) shopping list creator: one list, items with an
optional remark, tick when bought, autocompletion from earlier entries, and
"likely needed" suggestions ranked from purchase history.

Design: [shoppinglist-design-20261202.md](shoppinglist-design-20261202.md).

## Projects

- `ShoppingLists.Core` - models, matching, likelihood ranking, JSON storage (plain `net10.0`).
- `ShoppingLists.Core.Tests` - xunit tests for the core.
- `ShoppingLists` - the MAUI app (Android, iOS, Mac Catalyst, Windows).

## Build

```
dotnet test ShoppingLists.Core.Tests
dotnet build ShoppingLists/ShoppingLists.csproj -f net10.0-windows10.0.19041.0
```

The app needs the .NET MAUI workload (`dotnet workload install maui`).
