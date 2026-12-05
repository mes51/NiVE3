using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;

namespace NiVE3.PresetPlugin.Internal.View.Resource
{
    [ContentProperty(nameof(Templates))]
    class ValueDataTemplateSelector : DataTemplateSelector
    {
        static Dictionary<Type, Dictionary<string, PropertyInfo?>> PropertyCache { get; } = [];

        static Dictionary<Type, Dictionary<string, FieldInfo?>> FieldCache { get; } = [];

        public List<ValueDataTemplateItem> Templates { get; set; } = [];

        public string Path { get; set; } = "";

        string? LastPath { get; set; }

        string[] PathHierarchy { get; set; } = [];

        public override DataTemplate SelectTemplate(object? item, DependencyObject container)
        {
            if (LastPath != Path)
            {
                PathHierarchy = Path.Split('.', StringSplitOptions.RemoveEmptyEntries);
                LastPath = Path;
            }
            var value = item;
            foreach (var p in PathHierarchy)
            {
                value = GetValue(value, p);
            }

            return Templates.FirstOrDefault(t => Equals(t.Value, value))?.Template ?? base.SelectTemplate(item, container);
        }

        static object? GetValue(object? value, string propertyOrField)
        {
            if (value == null)
            {
                return null;
            }

            var type = value.GetType();
            if (!PropertyCache.TryGetValue(type, out var pc))
            {
                pc = [];
                PropertyCache.Add(type, pc);
            }
            if (!pc.TryGetValue(propertyOrField, out var propertyInfo))
            {
                propertyInfo = type.GetProperty(propertyOrField, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                pc.Add(propertyOrField, propertyInfo);
            }
            if (propertyInfo != null)
            {
                return propertyInfo.GetValue(value);
            }

            if (!FieldCache.TryGetValue(type, out var fc))
            {
                fc = [];
                FieldCache.Add(type, fc);
            }
            if (!fc.TryGetValue(propertyOrField, out var fieldInfo))
            {
                fieldInfo = type.GetField(propertyOrField, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                fc.Add(propertyOrField, fieldInfo);
            }
            if (fieldInfo != null)
            {
                return fieldInfo.GetValue(value);
            }

            return null;
        }
    }

    [ContentProperty(nameof(Template))]
    class ValueDataTemplateItem
    {
        public DataTemplate? Template { get; set; }

        public object? Value { get; set; }
    }
}
