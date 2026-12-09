using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Resources;
using A5Soft.CARMA.Domain.Metadata.DataAnnotations;
using A5Soft.CARMA.Domain.Tests.Infrastructure;

// the test assembly's texts: its own resources first, the "host" resources after them
[assembly: DisplayResources(typeof(TestResources), Order = 0)]
[assembly: DisplayResources(typeof(HostTestResources), Order = 1)]

namespace A5Soft.CARMA.Domain.Tests.Infrastructure
{
    /// <summary>
    /// The texts of the test fixtures, in English (the neutral resources) and Lithuanian ("lt"). Fixed data: nothing
    /// changes it at run time.
    /// </summary>
    public static class TestResources
    {
        public static ResourceManager ResourceManager { get; } = new DictionaryResourceManager(new Dictionary<string, Dictionary<string, object>>
        {
            [string.Empty] = new Dictionary<string, object>
            {
                ["Invoice_NameForNew"] = "New invoice",
                ["Invoice_NameForOld"] = "Invoice",
                ["Invoice_HelpUri"] = "https://help.example/invoice",
                ["Invoice.Number_Name"] = "Number",
                ["Invoice.Number_ShortName"] = "No.",
                ["Invoice.Number_Description"] = "The invoice number",
                ["Invoice.Number_Prompt"] = "Enter the number",
                ["Invoice.Date_Name"] = "Date",
                ["Invoice.Approve_Name"] = "Approve the invoice",
                ["Method.Reject_Name"] = "Reject the invoice",
                ["Described_NameForNew"] = "New described",
                ["Described_NameForOld"] = "Described",
                ["Named.Title_Name"] = "Title (interface)",
                ["Override.Title_Name"] = "Title (class)",
                ["Nullable.Amount_Name"] = "Amount",
                ["Nullable.Amount_NullValue"] = "(none)",
                ["Color.Red_Name"] = "Red colour",
                ["Color.Red_ShortName"] = "R",
                ["Color.Red_Description"] = "The colour red",
                ["Color.Green_Name"] = "Green colour",
                ["Rights.Read_Name"] = "Read",
                ["Rights.Write_Name"] = "Write",
                ["ApproveUseCase_ButtonTitle"] = "Approve",
                ["ApproveUseCase_MenuTitle"] = "Approve invoices",
                ["ApproveUseCase_ConfirmationQuestion"] = "Approve the invoice?",
                ["Reports_MenuText"] = "Reports",
                ["Shared_Name"] = "Plugin text",
                ["Lang_Name"] = "English",
                ["Picture_Name"] = new byte[] { 1, 2, 3 },
                ["Person_Name"] = "Person",
                ["Person.Email_Name"] = "E-mail"
            },
            ["lt"] = new Dictionary<string, object>
            {
                ["Invoice_NameForNew"] = "Nauja sąskaita",
                ["Invoice_NameForOld"] = "Sąskaita",
                ["Invoice.Number_Name"] = "Numeris",
                ["Invoice.Number_ShortName"] = "Nr.",
                ["Invoice.Number_Description"] = "Sąskaitos numeris",
                ["Invoice.Number_Prompt"] = "Įveskite numerį",
                ["Invoice.Approve_Name"] = "Patvirtinti sąskaitą",
                ["Color.Red_Name"] = "Raudona",
                ["Color.Green_Name"] = "Žalia spalva, labai ilga",
                ["Lang_Name"] = "Lietuviškai"
            }
        });
    }

    /// <summary>
    /// The texts a host would share with a plugin: looked up after <see cref="TestResources"/>.
    /// </summary>
    public static class HostTestResources
    {
        public static ResourceManager ResourceManager { get; } = new DictionaryResourceManager(new Dictionary<string, Dictionary<string, object>>
        {
            [string.Empty] = new Dictionary<string, object>
            {
                ["Shared_Name"] = "Host text",
                ["HostOnly_Name"] = "Host only"
            }
        });
    }

    /// <summary>
    /// The texts of another assembly (a dynamic one, see <see cref="TestAssemblies"/>).
    /// </summary>
    public static class OtherAssemblyResources
    {
        public static ResourceManager ResourceManager { get; } = new DictionaryResourceManager(new Dictionary<string, Dictionary<string, object>>
        {
            [string.Empty] = new Dictionary<string, object>
            {
                ["Other_Name"] = "Other assembly text"
            }
        });
    }

    /// <summary>
    /// A resource type without a static resource manager.
    /// </summary>
    public static class ResourcesWithoutManager
    {
        public static string Text => "text";
    }

    /// <summary>
    /// A resource manager over dictionaries per culture name (empty for the neutral resources). Like the generated
    /// one, it falls back through the parent cultures to the neutral resources, and throws when a string is asked of a
    /// non-string entry.
    /// </summary>
    public sealed class DictionaryResourceManager : ResourceManager
    {
        private readonly Dictionary<string, Dictionary<string, object>> _cultures;

        public DictionaryResourceManager(Dictionary<string, Dictionary<string, object>> cultures)
        {
            _cultures = cultures ?? throw new ArgumentNullException(nameof(cultures));
        }

        public override string GetString(string name, CultureInfo culture)
        {
            var value = GetObject(name, culture);
            if (null != value && !(value is string)) throw new InvalidOperationException(
                $"Resource '{name}' is not a String.");
            return (string)value;
        }

        public override object GetObject(string name, CultureInfo culture)
        {
            for (var current = culture ?? CultureInfo.CurrentUICulture; ; current = current.Parent)
            {
                if (_cultures.TryGetValue(current.Name, out var entries) && entries.TryGetValue(name, out var value))
                    return value;
                if (current.Equals(CultureInfo.InvariantCulture)) return null;
            }
        }

        public override ResourceSet GetResourceSet(CultureInfo culture, bool createIfNotExists, bool tryParents)
        {
            for (var current = culture ?? CultureInfo.CurrentUICulture; ; current = current.Parent)
            {
                if (_cultures.TryGetValue(current.Name, out var entries)) return new DictionaryResourceSet(entries);
                if (!tryParents || current.Equals(CultureInfo.InvariantCulture)) return null;
            }
        }

        private sealed class DictionaryResourceSet : ResourceSet
        {
            public DictionaryResourceSet(Dictionary<string, object> entries) : base(new Reader(entries)) { }
        }

        private sealed class Reader : IResourceReader
        {
            private readonly Hashtable _entries;

            public Reader(Dictionary<string, object> entries) => _entries = new Hashtable(entries);

            public IDictionaryEnumerator GetEnumerator() => _entries.GetEnumerator();

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

            public void Close() { }

            public void Dispose() { }
        }
    }
}
