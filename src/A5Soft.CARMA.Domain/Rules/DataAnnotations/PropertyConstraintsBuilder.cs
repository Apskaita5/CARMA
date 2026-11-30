using System;
using System.Collections.Generic;
using System.Linq;
using A5Soft.CARMA.Domain.Files;

namespace A5Soft.CARMA.Domain.Rules.DataAnnotations
{
    /// <summary>
    /// Collects the constraints of a property from its rules (<see cref="IConstraintSource"/>); merging keeps the
    /// narrowest limit.
    /// </summary>
    public sealed class PropertyConstraintsBuilder
    {
        private List<FileType> _allowedFileTypes;


        internal PropertyConstraintsBuilder() { }


        /// <summary>Gets whether a value is required.</summary>
        public bool IsRequired { get; private set; }

        /// <summary>Gets the min length; null for none.</summary>
        public int? MinLength { get; private set; }

        /// <summary>Gets the max length; null for none.</summary>
        public int? MaxLength { get; private set; }

        /// <summary>Gets the min value; null for none.</summary>
        public double? MinValue { get; private set; }

        /// <summary>Gets the max value; null for none.</summary>
        public double? MaxValue { get; private set; }

        /// <summary>Gets the allowed file types; empty for any.</summary>
        public IReadOnlyList<FileType> AllowedFileTypes
            => (IReadOnlyList<FileType>)_allowedFileTypes ?? Array.Empty<FileType>();

        /// <summary>Gets the max file size in MB; null for none.</summary>
        public int? MaxFileSizeMB { get; private set; }


        /// <summary>Requires a value.</summary>
        public PropertyConstraintsBuilder SetRequired()
        {
            IsRequired = true;
            return this;
        }

        /// <summary>Sets a min length (the greatest wins).</summary>
        public PropertyConstraintsBuilder SetMinLength(int minLength)
        {
            MinLength = null == MinLength ? minLength : System.Math.Max(MinLength.Value, minLength);
            return this;
        }

        /// <summary>Sets a max length (the least wins).</summary>
        public PropertyConstraintsBuilder SetMaxLength(int maxLength)
        {
            MaxLength = null == MaxLength ? maxLength : System.Math.Min(MaxLength.Value, maxLength);
            return this;
        }

        /// <summary>Sets a min value (the greatest wins).</summary>
        public PropertyConstraintsBuilder SetMinValue(double minValue)
        {
            MinValue = null == MinValue ? minValue : System.Math.Max(MinValue.Value, minValue);
            return this;
        }

        /// <summary>Sets a max value (the least wins).</summary>
        public PropertyConstraintsBuilder SetMaxValue(double maxValue)
        {
            MaxValue = null == MaxValue ? maxValue : System.Math.Min(MaxValue.Value, maxValue);
            return this;
        }

        /// <summary>Sets the allowed file types (intersected with those set before).</summary>
        public PropertyConstraintsBuilder SetAllowedFileTypes(IEnumerable<FileType> fileTypes)
        {
            if (null == fileTypes) throw new ArgumentNullException(nameof(fileTypes));
            var types = fileTypes.Distinct().ToList();
            _allowedFileTypes = null == _allowedFileTypes ? types : _allowedFileTypes.Intersect(types).ToList();
            return this;
        }

        /// <summary>Sets a max file size in MB (the least wins).</summary>
        public PropertyConstraintsBuilder SetMaxFileSizeMB(int maxSizeMB)
        {
            MaxFileSizeMB = null == MaxFileSizeMB ? maxSizeMB : System.Math.Min(MaxFileSizeMB.Value, maxSizeMB);
            return this;
        }
    }
}
