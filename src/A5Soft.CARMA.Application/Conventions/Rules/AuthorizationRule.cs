using System;
using System.Linq;
using System.Reflection;
using A5Soft.CARMA.Application.Authorization;
using A5Soft.CARMA.Domain;
using A5Soft.CARMA.Domain.Conventions;

namespace A5Soft.CARMA.Application.Conventions.Rules
{
    /// <summary>
    /// <see cref="CarmaRules.Authorization"/>: every use case interface, remote or local, declares exactly one
    /// authorization; each permission type is a concrete <see cref="Permission"/> with a public parameterless
    /// constructor; an app scoped use case does not require only tenant scoped permissions. Security: also at startup.
    /// </summary>
    internal sealed class AuthorizationRule : ApplicationConventionRule
    {
        public override string Name => CarmaRules.Authorization;

        public override ConventionScope Scope => ConventionScope.Both;

        protected override void Check(ApplicationConventionContext context)
        {
            foreach (var useCase in context.LocalUseCases.Concat(context.RemoteUseCases).Distinct())
                CheckInterface(context, useCase);
        }

        /// <summary>
        /// Checks the authorization attributes of a use case interface, remote or local.
        /// </summary>
        private void CheckInterface(ApplicationConventionContext context, Type interfaceType)
        {
            var authorize = interfaceType.GetCustomAttribute<AuthorizeAttribute>(false);
            var anonymous = interfaceType.IsDefined(typeof(AllowAnonymousAttribute), false);
            var secondFactorPending = interfaceType.IsDefined(typeof(AllowSecondFactorPendingAttribute), false);
            var adminOnly = interfaceType.IsDefined(typeof(AllowAdminOnlyAttribute), false);
            var attrCount = null == authorize ? 0 : 1;
            if (anonymous) attrCount += 1;
            if (secondFactorPending) attrCount += 1;
            if (adminOnly) attrCount += 1;

            if (attrCount < 1)
            {
                context.Report(this, interfaceType, string.Empty,
                    $"declares no authorization: mark it with [{nameof(AuthorizeAttribute).Replace("Attribute", "")}], " +
                    $"[{nameof(AllowAnonymousAttribute).Replace("Attribute", "")}], " +
                    $"[{nameof(AllowSecondFactorPendingAttribute).Replace("Attribute", "")}] or " +
                    $"[{nameof(AllowAdminOnlyAttribute).Replace("Attribute", "")}]");
                return;
            }

            if (attrCount > 1) context.Report(this, interfaceType, string.Empty,
                "declares multiple authorization attributes");

            if (null == authorize || authorize.PermissionTypes.Count < 1) return;

            var tenantScopedOnly = true;
            foreach (var type in authorize.PermissionTypes)
            {
                if (null == type || !typeof(Permission).IsAssignableFrom(type) || type.IsAbstract
                    || type.ContainsGenericParameters || null == type.GetConstructor(Type.EmptyTypes))
                {
                    context.Report(this, interfaceType, "[Authorize]",
                        $"{type?.FullName ?? "null"} is not a concrete {nameof(Permission)} with a public parameterless constructor");
                    tenantScopedOnly = false;
                    continue;
                }

                try
                {
                    if (!((Permission)Activator.CreateInstance(type)).IsTenantScoped) tenantScopedOnly = false;
                }
                catch (Exception e)
                {
                    context.Report(this, interfaceType, "[Authorize]",
                        $"permission {type.FullName} cannot be created: {(e.InnerException ?? e).Message}");
                    tenantScopedOnly = false;
                }
            }

            if (tenantScopedOnly && !adminOnly && !interfaceType.IsDefined(typeof(TenantScopedAttribute), false))
                context.Report(this, interfaceType, "[Authorize]",
                    "is app scoped but requires only tenant scoped permissions, which no one holds outside a tenant " +
                    "(only an admin could invoke it)");
        }
    }
}
