using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using A5Soft.CARMA.Domain;
using A5Soft.CARMA.Domain.Metadata.DataAnnotations;

namespace A5Soft.CARMA.Application.Conventions.Rules
{
    /// <summary>
    /// The resource keys declared by metadata attributes, with the members each requires, for
    /// <see cref="ResourceKeysRule"/> and the orphan check (<see cref="ResourceUsageRule"/>).
    /// </summary>
    internal static class ResourceKeyUsages
    {
        /// <summary>
        /// The members a display text entry may end with (longest first, so "ShortName" wins over "Name"). The main
        /// menu's member (<see cref="DefaultMetadataProvider.MenuTextMember"/>) is deliberately not among them: only the
        /// menu building code knows its keys.
        /// </summary>
        internal static readonly string[] KnownMembers = new[]
        {
            DisplayAttribute.NameMember, DisplayAttribute.ShortNameMember, DisplayAttribute.DescriptionMember,
            DisplayAttribute.PromptMember, DisplayAttribute.EditHintMember, DisplayAttribute.NullValueMember,
            ClassDescriptionAttribute.NameForNewMember, ClassDescriptionAttribute.NameForOldMember,
            ClassDescriptionAttribute.HelpUriMember, UseCaseDescriptionAttribute.ButtonTitleMember,
            UseCaseDescriptionAttribute.MenuTitleMember, UseCaseDescriptionAttribute.ConfirmationQuestionMember,
            UseCaseDescriptionAttribute.BulkConfirmationQuestionMember, UseCaseDescriptionAttribute.SuccessMessageMember,
            UseCaseDescriptionAttribute.HelpUriMember, MethodDescriptionAttribute.NameMember
        }.Distinct().OrderByDescending(m => m.Length).ToArray();


        /// <summary>
        /// The keys declared by types and enums, with the members each requires: Name and Description for a property;
        /// Name for an enum value; NameForNew for a type, plus NameForOld for an entity type (one with an identity); Name
        /// for a method; none for a use case (its texts depend on how the app uses it).
        /// </summary>
        internal static List<KeyUsage> Of(IEnumerable<Type> metadataTypes, IEnumerable<Type> enumTypes)
        {
            const BindingFlags declared = BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly;
            var propertyMembers = new[] { DisplayAttribute.NameMember, DisplayAttribute.DescriptionMember };
            var enumMembers = new[] { DisplayAttribute.NameMember };
            var methodMembers = new[] { MethodDescriptionAttribute.NameMember };
            var result = new List<KeyUsage>();

            foreach (var type in enumTypes)
            {
                foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.Static))
                {
                    var display = field.GetCustomAttribute<DisplayAttribute>(false);
                    if (null != display) result.Add(new KeyUsage(type, field, field.Name, display.Key, enumMembers));
                }
            }

            foreach (var type in metadataTypes)
            {
                var classDescription = type.GetCustomAttribute<ClassDescriptionAttribute>(false);
                if (null != classDescription) result.Add(new KeyUsage(type, null, string.Empty, classDescription.Key,
                    IsEntity(type)
                        ? new[] { ClassDescriptionAttribute.NameForNewMember, ClassDescriptionAttribute.NameForOldMember }
                        : new[] { ClassDescriptionAttribute.NameForNewMember }));

                var useCaseDescription = type.GetCustomAttribute<UseCaseDescriptionAttribute>(false);
                if (null != useCaseDescription) result.Add(new KeyUsage(type, null, string.Empty, useCaseDescription.Key,
                    Array.Empty<string>()));

                foreach (var method in type.GetMethods(declared))
                {
                    var methodDescription = method.GetCustomAttribute<MethodDescriptionAttribute>(false);
                    if (null != methodDescription) result.Add(new KeyUsage(type, method, method.Name, methodDescription.Key,
                        methodMembers));
                }

                foreach (var property in type.GetProperties(declared))
                {
                    var display = property.GetCustomAttribute<DisplayAttribute>(false);
                    if (null != display) result.Add(new KeyUsage(type, property, property.Name, display.Key,
                        propertyMembers));
                }
            }

            return result;
        }

        /// <summary>
        /// Whether a type has an identity (implements <see cref="IDomainEntity{T}"/>), i.e. is not a singleton.
        /// </summary>
        private static bool IsEntity(Type type)
            => type.GetInterfaces().Concat(type.IsInterface ? new[] { type } : Array.Empty<Type>())
                .Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IDomainEntity<>));


        /// <summary>A resource key declared on a type or member, with the members it requires.</summary>
        internal sealed class KeyUsage
        {
            public KeyUsage(Type subject, MemberInfo member, string path, string key, IReadOnlyList<string> required)
            {
                Subject = subject;
                Member = member;
                Path = path;
                Key = key;
                Required = required;
            }

            public Type Subject { get; }
            public MemberInfo Member { get; }
            public string Path { get; }
            public string Key { get; }
            public IReadOnlyList<string> Required { get; }
        }
    }
}
