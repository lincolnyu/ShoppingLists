# ShoppingList App

Need a simple app (mobile mainly) for user to
- keep track of their day-to-day items, mainly fresh goods
- generate shop list based remaining items.

## Repo
https://github.com/lincolnyu/ShoppingLists

## Language choice
C#
## Crossplatform
Visual studio crossplatform support to target Android, Windows (if possible, for RAD and POC), and potentially also iOS (later).

## Data structure

Just design guideline pseudo code here...

```
class Tag {                                         // Reserved for future versions. Not currently used in UI.
    string Name;
}

class Unit {
    string Text;
    double Rate;                                    // Convert to default rate
}

class ItemType {
    string Name;                                    // Name of the type
    string DefaultUnit;                             // kg, typical piece, ...
    TimeSpan? AlertBeforeExpiry;
    Tag[] Tags;                                     // Reserved for future versions. Not currently used in UI.
}

class Item {
    ItemType Type;
    
    DateTime? PurchaseDate;                         // Optional, for reference only
    DateTime? ExpiryDate;
    Unit? OverridingUnit;                           // Overriding unit and conversion rate to default unit. In the first version it probable will be left null

    double Quantity;                                // Remaining quantity (even expired)
    Tag[] Tags;                                     // Reserved for future versions. Not currently used in UI.
} 

Dictionary<string,ItemType> ItemTypes;

Dictionary<ItemTypes,List<Item>> Inventory;

class ShoppingListEntry {
    ItemType ItemType;
    double Quantity;                                // in `OverridingUnit` or `DefaultUnit`
    Unit? OverridingUnit;
}

class ShoppingList {
    List<ShoppingListEntry> Entries;
}

List<ShoppingList> ShoppingLists;                   // multiple shopping list is supported

List<ShoppingListEntry> Objective;                  // Target quantities

```

## Logics

```
Dictionary<(Unit, double)> GetRemainingQuantity(ItemType type) {
    var result = [];
    var items = Inventory.TryGet(type);
    foreach (var item in items) {
        if (item.ExpiryDate < now + ExpiryThreshold) continue;
        result[item.OverridingUnit] += item.Quantity
    }
}

ShoppingList GenerateShoppingListForRemainingRequests(Objective objective) {
    Dictionary<(ItemType, string), double> alreadyInShoppingLists = [];
    foreach (var shoppingList in ShoppingLists) {
        foreach(var entry in shoppingList.Entries) {
            alreadyInShoppingLists[(entry.ItemType, entry.OverridingUnit)] += entry.Quantity;
        }
    }
    Dictionary<ItemType, Dictionary<Unit,double>> newSL = [];
    foreach (var entry in objective) {
        var type = entry.ItemType;
        var quantity = entry.Quantity;
        var unit = entry.OverridingUnit;
        
        var remaining = GetRemainingQuantity(type);
        var remainingQuantity = remaining.Get(unit).Or(0)
        var quanityAlreadyInSL = alreadyInShoppingLists.TryGet(type).Get(unit).Or(0);

        var required = quantity - (remainingQuantity + quanityAlreadyInSL); 
        newSL[type][unit] += required;
    }

    foreach (var (type, typeData) in newSL) {
        var totalMinus = 0;
        foreach(var (unit, quanity) in typeData) {
            if (quantity < 0) {
                totalMinus += quantity * unit?.Rate??1;
            }
            typeData.Remove(unit);
        }
        if(totalMinus < 0) {
            foreach(var (unit, quanity) in typeData) {
                q = totalMinus / unit?.Rate??1;
                if (quantity + q <= 0) {
                    typeData.Remove(unit);
                    totalMinus += quantity * unit?.Rate??1;
                } else {
                    quantity -= q;
                    totalMinus = 0;
                    break;
                }
            }
            if (totalMinus < 0) {
                typeData[null] = totalMinus;  
            }
        }
    }

    ShoppingList newShoppingList = new();
    foreach (var (type, typeData) in newSL) {
        foreach(var (unit, quantity) in typeData) {
            newShoppingList.Add(new ShoppingListEntry {
                ItemType: type,
                Quantity: quantity,
                OverridingUnit: unit
            })
        }
    }
    return newShoppingList;
} 
```

## UI hierarchy
The UI pages are naturally organised in a hierarchy. e.g.
- Detailed property view page of a list item is owned by the **list UI** of the item.
- If a list item's content is a list (like `List<Item>` in the inventory), then it's a **list UI** of `Item`s owned by a **list UI** of `ItemType`s. 
A 'back' button (top left) / or swipe to the left to get back to a previous level or owner of the current view.
A 'home' button to get back to the home screen

## List UI

**List UI** here is defined as a typical UI design for a list of items that allows adding/updating/removing. It lists all items in one page e.g. in a list box. 
Each item can be edited (if applicable) in the page for a small set of frequently used properties, with other properties edited in full property editing view (when kebab button clicked), which is a new page (with a navigate back to navigate back).
The list may be sorted/groiuped by certain criteria
Each item can be deleted. (delete button displayed when in 'selection mode').
In selection mode, can select multiple item and delete them all together (delete button at the top). And there is a select all button at the top as well.
A new item can be added at the bottom (with a plus button somewhere there).
In selection mode, items can be dragged to reorder (handle on the left hand side).

## Basic (v1) Features & User Interface

When first enter the app, show the home screen with the following options
- Inventory
- Objective
- Shopping
- Settings

### Inventory
Represented by a list UI for `ItemType` collection `Inventory`'s keys (or ItemTypes). It can be re-sorted alphabetically and grouped by availability(true = some in stock/false).

For each `ItemType`, clicking it will EXPAND a list below it, An embedded list UI for `List<Item>` of the Value corresponding to the key.

### Objective
A list UI for the key value pairs in collection `Objective`.

### Shopping 
A list UI for `ShoppingList` collection `ShoppingLists`
When Add new is clicked, a new shopping list is generated and pupulated with `GenerateShoppingListForRemainingRequests()`

For each `ShoppingList` item, click open:
Another list UI for `ShoppingListEntry` collection: `ShoppingList.Entries`

#### Execute a shopping list

In the list UI for each `ShoppingList` item, showing the colleciton of `ShoppingListEntry`:
tag
The entry should show its

- Tick the checkbox, 
- (optional) Specify expiry date
- (optional) Specify the quantiy
a new `Item` is created in the inventory, or if there is an existing one with same ExpiryDate (including null) and `OverridingUnit`.

```
Item {
    Type = derived from the shopping list item
    Quantity = derived from the shopping list item
    ExpiryDate = if specified
    PurchaseDate = now
}
```

If the checkbox is unticked, the item creation/added will be reverted.
Once the checkbox is ticked, its fields becomes uneditable.

A `ShoppingList` can then be archived or deleted (even before all the items are ticked, with a warning).

#### Update inventory

Item quantity can currently only be manually edited ('spinbox'). When the quantity is reduced to 0, it's automatically removed.

### Settings

- Overall 'Alert before expiry' option to turn on / off the notification.
- Default (initial) value for `AlertBeforeExpiry` for each `ItemType`.

#### Alert

Check once a day and push notification of a list of items that are already expired or close to expiry as per `AlertBeforeExpiry`.
