using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace ErpDemo.Web.Models;

public static class EnumExtensions
{
    public static string GetDisplayName(this Enum value) =>
        value.GetType().GetField(value.ToString())?
            .GetCustomAttribute<DisplayAttribute>()?.GetName() ?? value.ToString();
}

