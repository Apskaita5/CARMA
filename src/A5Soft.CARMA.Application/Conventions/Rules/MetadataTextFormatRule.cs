using System;
using System.Globalization;
using A5Soft.CARMA.Domain.Conventions;
using A5Soft.CARMA.Domain.Metadata;

namespace A5Soft.CARMA.Application.Conventions.Rules
{
    /// <summary>
    /// <see cref="CarmaRules.MetadataTextFormat"/>: the confirmation question, the bulk confirmation question and the
    /// success message of every use case interface are, in every culture checked, well-formed format strings filling at
    /// most <c>{0}</c> (literal braces doubled).
    /// </summary>
    internal sealed class MetadataTextFormatRule : ApplicationConventionRule
    {
        public override string Name => CarmaRules.MetadataTextFormat;

        protected override void Check(ApplicationConventionContext context)
        {
            if (context.UseCaseInterfaces.Count < 1) return;

            var uiCulture = CultureInfo.CurrentUICulture;
            var culture = CultureInfo.CurrentCulture;
            try
            {
                foreach (var current in context.Cultures)
                {
                    CultureInfo.CurrentUICulture = current;
                    CultureInfo.CurrentCulture = current;

                    foreach (var useCase in context.UseCaseInterfaces)
                    {
                        void CheckText(string member, Func<IUseCaseMetadata, string> get)
                        {
                            string text;
                            try
                            {
                                text = get(context.Metadata.GetUseCaseMetadata(useCase));
                            }
                            catch (Exception ex)
                            {
                                context.Report(this, useCase, member,
                                    $"cannot be read in culture '{current.Name}': {ex.Message}");
                                return;
                            }

                            if (string.IsNullOrEmpty(text)) return;
                            try
                            {
                                string.Format(CultureInfo.InvariantCulture, text, "probe");
                            }
                            catch (FormatException)
                            {
                                context.Report(this, useCase, member, $"in culture '{current.Name}' is not a well-formed " +
                                    $"format string (\"{text}\"): only {{0}} is filled in, and literal braces are doubled");
                            }
                        }

                        CheckText(nameof(IUseCaseMetadata.GetConfirmationQuestion), m => m?.GetConfirmationQuestion());
                        CheckText(nameof(IUseCaseMetadata.GetBulkConfirmationQuestion),
                            m => m?.GetBulkConfirmationQuestion());
                        CheckText(nameof(IUseCaseMetadata.GetSuccessMessage), m => m?.GetSuccessMessage());
                    }
                }
            }
            finally
            {
                CultureInfo.CurrentUICulture = uiCulture;
                CultureInfo.CurrentCulture = culture;
            }
        }
    }
}
