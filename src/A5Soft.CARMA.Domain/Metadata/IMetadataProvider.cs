using System;

namespace A5Soft.CARMA.Domain.Metadata
{
    /// <summary>
    /// Common interface for metadata providers (services) for use in dependency injection.
    /// </summary>
    [Service(ServiceLifetime.Singleton)]
    public interface IMetadataProvider
    {
        /// <summary>
        /// Gets metadata for the entity type specified.
        /// </summary>
        /// <param name="entityType">a type of the entity to get metadata for</param>
        /// <returns>metadata for the entity type specified</returns>
        IEntityMetadata GetEntityMetadata(Type entityType);

        /// <summary>
        /// Gets metadata for the entity type specified.
        /// </summary>
        /// <typeparam name="T">a type of the entity to get metadata for</typeparam>
        /// <returns>metadata for the entity type specified</returns>
        IEntityMetadata GetEntityMetadata<T>();

        /// <summary>
        /// Gets metadata for the use case type specified.
        /// </summary>
        /// <param name="useCaseType">a type of the use case to get metadata for</param>
        /// <returns>metadata for the use case type specified</returns>
        IUseCaseMetadata GetUseCaseMetadata(Type useCaseType);

        /// <summary>
        /// Gets metadata for the use case type specified.
        /// </summary>
        /// <typeparam name="T">a type of the use case to get metadata for</typeparam>
        /// <returns>metadata for the use case type specified</returns>
        IUseCaseMetadata GetUseCaseMetadata<T>();

        /// <summary>
        /// Gets metadata for the enum type specified.
        /// </summary>
        /// <param name="enumType">an enum type or a nullable enum type</param>
        /// <returns>metadata for the enum type specified</returns>
        IEnumMetadata GetEnumMetadata(Type enumType);

        /// <summary>
        /// Gets metadata for the enum type specified.
        /// </summary>
        /// <typeparam name="TEnum">an enum type or a nullable enum type</typeparam>
        /// <returns>metadata for the enum type specified</returns>
        IEnumMetadata GetEnumMetadata<TEnum>();

        /// <summary>
        /// Gets a main menu text by its text key, in the current UI culture, as the assembly of the owner type resolves
        /// it (the default provider: the entry <c>{key}_MenuText</c>, <see cref="DataAnnotations.DefaultMetadataProvider.MenuTextMember"/>,
        /// in the resources the assembly declares, see <see cref="DataAnnotations.DisplayResourcesAttribute"/>).
        /// </summary>
        /// <param name="owner">the type building the menu part (the app's menu provider, a plugin's menu, the GUI
        /// app's builder), whose assembly holds the texts</param>
        /// <param name="key">the menu text key</param>
        /// <returns>the text; null if there is none</returns>
        /// <exception cref="InvalidOperationException">the owner's assembly declares no resources</exception>
        string GetMenuText(Type owner, string key);
    }
}
