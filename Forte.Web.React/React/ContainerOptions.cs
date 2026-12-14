using System;
using System.Text.RegularExpressions;

namespace Forte.Web.React.React;

public class ContainerOptions
{
    private static readonly Regex ValidId = new("^[A-Za-z0-9_-]+$", RegexOptions.Compiled);
    public string? Id { get; }
    public string? ClassName { get; }

    public ContainerOptions(string? id = null, string? className = null)
    {
        if (string.IsNullOrEmpty(id))
        {
            id = null;
        }

        if (string.IsNullOrEmpty(className))
        {
            className = null;
        }

        if (id != null && !ValidId.IsMatch(id))
        {
            throw new ArgumentException($"Invalid container id '{id}'. Allowed characters: A-Z, a-z, 0-9, '_' and '-'.",
                nameof(id));
        }

        Id = id;
        ClassName = className;
    }
}
