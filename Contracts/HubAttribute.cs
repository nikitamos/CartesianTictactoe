using System.Reflection;

namespace Contracts;

/// <summary>
/// Specifies that the interface represents a SignalR hub.
/// </summary>
/// <param name="path">Route to the hub relative to the server base URL, starting with slash</param>
[AttributeUsage(AttributeTargets.Interface, Inherited = false, AllowMultiple = false)]
public sealed class HubAttribute(string path) : Attribute
{
    public string HubPath { get; private set; } = path;
}

public static class HubContract
{
    /// <summary>
    /// Gets path specified in the <see cref="HubAttribute"/> of the interface.
    /// </summary>
    /// <typeparam name="THubContract">Hub contract</typeparam>
    /// <exception cref="InvalidOperationException">Thrown if <typeparam name="THubContract"/> does not have the <see cref="HubAttribute"/> </exception>
    /// <returns>Path of the hub</returns>
    public static string GetPath<THubContract>()
    {
        var attr = typeof(THubContract).GetCustomAttribute<HubAttribute>()
            ?? throw new InvalidOperationException($"{typeof(THubContract)} does not have [Hub] attribute. You should provide configuration manually");
        return attr.HubPath;
    }
}
