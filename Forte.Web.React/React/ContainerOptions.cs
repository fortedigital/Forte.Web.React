using System;
using System.Text.RegularExpressions;

namespace Forte.Web.React.React;

public class ContainerOptions
{
    private static readonly Regex ValidId = new("^[A-Za-z0-9_-]+$", RegexOptions.Compiled);

    private string? _id;
    private string? _className;

    /// <summary>
    /// Id of the container element. Null or empty means a generated id.
    /// Allowed characters: A-Z, a-z, 0-9, '_' and '-'.
    /// </summary>
    public string? Id
    {
        get => _id;
        set
        {
            if (string.IsNullOrEmpty(value))
            {
                _id = null;
                return;
            }

            if (!ValidId.IsMatch(value))
            {
                throw new ArgumentException(
                    $"Invalid container id '{value}'. Allowed characters: A-Z, a-z, 0-9, '_' and '-'.",
                    nameof(Id));
            }

            _id = value;
        }
    }

    public string? ClassName
    {
        get => _className;
        set => _className = string.IsNullOrEmpty(value) ? null : value;
    }
}
