namespace ShoppingLists.Core;

public interface IDataStore
{
    Task<ShoppingData> LoadAsync();
    Task SaveAsync(ShoppingData data);
}
