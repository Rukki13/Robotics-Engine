using System;

namespace TruOS.Shared.Features.AppData
{
    /// <summary>
    /// Marks a SaveData field as searchable in the Save Data Browser editor window.
    /// The field's value will be included when searching for SaveData instances.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public sealed class SearchableAttribute : Attribute { }
}
