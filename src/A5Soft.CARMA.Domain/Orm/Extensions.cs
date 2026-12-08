using System;
using System.Diagnostics;
using System.Globalization;

namespace A5Soft.CARMA.Domain.Orm
{
    /// <summary>
    /// Methods for maping <see cref="DomainEntityIdentity{T}"/> and database key values.
    /// </summary>
    public static class Extensions
    {
        /// <summary>
        /// Converts the primitive key value to <see cref="DomainEntityIdentity{T}"/>
        /// </summary>
        /// <typeparam name="T">a type of the <see cref="DomainEntity{T}"/> that the key is meant to identify</typeparam>
        /// <returns>a <see cref="DomainEntityIdentity{T}"/> for the key value</returns>
        [DebuggerHidden]
        [DebuggerStepThrough]
        public static DomainEntityIdentity<T> ToIdentity<T>(this int? key)
        {
            if (key.HasValue && key.Value > 0) return
                new DomainEntityIdentity<T>(key.Value.ToString(CultureInfo.InvariantCulture));
            return null;
        }

        /// <summary>
        /// Converts the primitive key value to <see cref="DomainEntityIdentity{T}"/>
        /// </summary>
        /// <typeparam name="T">a type of the <see cref="DomainEntity{T}"/> that the key is meant to identify</typeparam>
        /// <returns>a <see cref="DomainEntityIdentity{T}"/> for the key value</returns>
        [DebuggerHidden]
        [DebuggerStepThrough]
        public static DomainEntityIdentity<T> ToIdentity<T>(this long? key)
        {
            if (key.HasValue && key.Value > 0) return
                new DomainEntityIdentity<T>(key.Value.ToString(CultureInfo.InvariantCulture));
            return null;
        }

        /// <summary>
        /// Converts the primitive key value to <see cref="DomainEntityIdentity{T}"/>
        /// </summary>
        /// <typeparam name="T">a type of the <see cref="DomainEntity{T}"/> that the key is meant to identify</typeparam>
        /// <returns>a <see cref="DomainEntityIdentity{T}"/> for the key value; null for none or zero</returns>
        [DebuggerHidden]
        [DebuggerStepThrough]
        public static DomainEntityIdentity<T> ToIdentity<T>(this uint? key)
        {
            if (key.HasValue && key.Value > 0) return
                new DomainEntityIdentity<T>(key.Value.ToString(CultureInfo.InvariantCulture));
            return null;
        }

        /// <summary>
        /// Converts the primitive key value to <see cref="DomainEntityIdentity{T}"/>
        /// </summary>
        /// <typeparam name="T">a type of the <see cref="DomainEntity{T}"/> that the key is meant to identify</typeparam>
        /// <returns>a <see cref="DomainEntityIdentity{T}"/> for the key value; null for none or zero</returns>
        [DebuggerHidden]
        [DebuggerStepThrough]
        public static DomainEntityIdentity<T> ToIdentity<T>(this ulong? key)
        {
            if (key.HasValue && key.Value > 0) return
                new DomainEntityIdentity<T>(key.Value.ToString(CultureInfo.InvariantCulture));
            return null;
        }

        /// <summary>
        /// Converts the primitive key value to <see cref="DomainEntityIdentity{T}"/>
        /// </summary>
        /// <typeparam name="T">a type of the <see cref="DomainEntity{T}"/> that the key is meant to identify</typeparam>
        /// <returns>a <see cref="DomainEntityIdentity{T}"/> for the key value; null for zero (or less)</returns>
        [DebuggerHidden]
        [DebuggerStepThrough]
        public static DomainEntityIdentity<T> ToIdentity<T>(this int key) => ((int?)key).ToIdentity<T>();

        /// <summary>
        /// Converts the primitive key value to <see cref="DomainEntityIdentity{T}"/>
        /// </summary>
        /// <typeparam name="T">a type of the <see cref="DomainEntity{T}"/> that the key is meant to identify</typeparam>
        /// <returns>a <see cref="DomainEntityIdentity{T}"/> for the key value; null for zero (or less)</returns>
        [DebuggerHidden]
        [DebuggerStepThrough]
        public static DomainEntityIdentity<T> ToIdentity<T>(this long key) => ((long?)key).ToIdentity<T>();

        /// <summary>
        /// Converts the primitive key value to <see cref="DomainEntityIdentity{T}"/>
        /// </summary>
        /// <typeparam name="T">a type of the <see cref="DomainEntity{T}"/> that the key is meant to identify</typeparam>
        /// <returns>a <see cref="DomainEntityIdentity{T}"/> for the key value; null for zero (or less)</returns>
        [DebuggerHidden]
        [DebuggerStepThrough]
        public static DomainEntityIdentity<T> ToIdentity<T>(this uint key) => ((uint?)key).ToIdentity<T>();

        /// <summary>
        /// Converts the primitive key value to <see cref="DomainEntityIdentity{T}"/>
        /// </summary>
        /// <typeparam name="T">a type of the <see cref="DomainEntity{T}"/> that the key is meant to identify</typeparam>
        /// <returns>a <see cref="DomainEntityIdentity{T}"/> for the key value; null for zero (or less)</returns>
        [DebuggerHidden]
        [DebuggerStepThrough]
        public static DomainEntityIdentity<T> ToIdentity<T>(this ulong key) => ((ulong?)key).ToIdentity<T>();

        /// <summary>
        /// Converts the primitive key value to <see cref="DomainEntityIdentity{T}"/>
        /// </summary>
        /// <typeparam name="T">a type of the <see cref="DomainEntity{T}"/> that the key is meant to identify</typeparam>
        /// <returns>a <see cref="DomainEntityIdentity{T}"/> for the key value</returns>
        [DebuggerHidden]
        [DebuggerStepThrough]
        public static DomainEntityIdentity<T> ToIdentity<T>(this Guid? key)
        {
            if (key.HasValue && key.Value != Guid.Empty) return
                new DomainEntityIdentity<T>(key.Value.ToString("N"));
            return null;
        }

        /// <summary>
        /// Converts the primitive key value to <see cref="DomainEntityIdentity{T}"/>
        /// </summary>
        /// <typeparam name="T">a type of the <see cref="DomainEntity{T}"/> that the key is meant to identify</typeparam>
        /// <returns>a <see cref="DomainEntityIdentity{T}"/> for the key value</returns>
        [DebuggerHidden]
        [DebuggerStepThrough]
        public static DomainEntityIdentity<T> ToIdentity<T>(this Guid key)
        {
            if (key != Guid.Empty) return
                new DomainEntityIdentity<T>(key.ToString("N"));
            return null;
        }

        /// <summary>
        /// Converts the primitive key value to <see cref="DomainEntityIdentity{T}"/>
        /// </summary>
        /// <typeparam name="T">a type of the <see cref="DomainEntity{T}"/> that the key is meant to identify</typeparam>
        /// <returns>a <see cref="DomainEntityIdentity{T}"/> for the key value</returns>
        [DebuggerHidden]
        [DebuggerStepThrough]
        public static DomainEntityIdentity<T> ToIdentity<T>(this string key)
        {
            if (!key.IsNullOrWhiteSpace()) return new DomainEntityIdentity<T>(key);
            return null;
        }

        /// <summary>
        /// Converts the <see cref="DomainEntityIdentity{T}"/> to a primitive key value used by a database.
        /// </summary>
        /// <typeparam name="T">a type of the <see cref="DomainEntity{T}"/> that the key is meant to identify</typeparam>
        /// <returns>a primitive key value for a database</returns>
        [DebuggerHidden]
        [DebuggerStepThrough]
        public static int AsInteger<T>(this DomainEntityIdentity<T> identity)
        {
            if (null == identity) throw new ArgumentNullException(nameof(identity));

            if (!int.TryParse(identity.Key, NumberStyles.None, CultureInfo.InvariantCulture, out var result))
                throw new ArgumentException($"Key value {identity.Key} is not an integer.", nameof(identity));

            if (result < 1)
                throw new ArgumentException($"Integer key value {result} is out of range.", nameof(identity));

            return result;
        }

        /// <summary>
        /// Converts the <see cref="DomainEntityIdentity{T}"/> to a primitive key value used by a database.
        /// </summary>
        /// <typeparam name="T">a type of the <see cref="DomainEntity{T}"/> that the key is meant to identify</typeparam>
        /// <returns>a primitive key value for a database</returns>
        [DebuggerHidden]
        [DebuggerStepThrough]
        public static int? AsNullableInteger<T>(this DomainEntityIdentity<T> identity)
        {
            if (null == identity || identity.Key.IsNullOrWhiteSpace()) return null;

            if (!int.TryParse(identity.Key, NumberStyles.None, CultureInfo.InvariantCulture, out var result))
                throw new ArgumentException($"Key value {identity.Key} is not an integer.", nameof(identity));

            if (result < 1) return null;

            return result;
        }

        /// <summary>
        /// Converts the <see cref="DomainEntityIdentity{T}"/> to a primitive key value used by a database.
        /// </summary>
        /// <typeparam name="T">a type of the <see cref="DomainEntity{T}"/> that the key is meant to identify</typeparam>
        /// <returns>a primitive key value for a database</returns>
        [DebuggerHidden]
        [DebuggerStepThrough]
        public static long AsLong<T>(this DomainEntityIdentity<T> identity)
        {
            if (null == identity) throw new ArgumentNullException(nameof(identity));

            if (!long.TryParse(identity.Key, NumberStyles.None, CultureInfo.InvariantCulture, out var result))
                throw new ArgumentException($"Key value {identity.Key} is not a int64.", nameof(identity));
            if (result < 1)
                throw new ArgumentException($"int64 key value {result} is out of range.", nameof(identity));

            return result;
        }

        /// <summary>
        /// Converts the <see cref="DomainEntityIdentity{T}"/> to a primitive key value used by a database.
        /// </summary>
        /// <typeparam name="T">a type of the <see cref="DomainEntity{T}"/> that the key is meant to identify</typeparam>
        /// <returns>a primitive key value for a database</returns>
        [DebuggerHidden]
        [DebuggerStepThrough]
        public static long? AsNullableLong<T>(this DomainEntityIdentity<T> identity)
        {
            if (null == identity || identity.Key.IsNullOrWhiteSpace()) return null;

            if (!long.TryParse(identity.Key, NumberStyles.None, CultureInfo.InvariantCulture, out var result))
                throw new ArgumentException($"Key value {identity.Key} is not a int64.", nameof(identity));

            if (result < 1) return null;

            return result;
        }

        /// <summary>
        /// Converts the <see cref="DomainEntityIdentity{T}"/> to a primitive key value used by a database.
        /// </summary>
        /// <typeparam name="T">a type of the <see cref="DomainEntity{T}"/> that the key is meant to identify</typeparam>
        /// <returns>a primitive key value for a database</returns>
        /// <exception cref="ArgumentException">the key is not a positive uint32 (digits only)</exception>
        [DebuggerHidden]
        [DebuggerStepThrough]
        public static uint AsUInt<T>(this DomainEntityIdentity<T> identity)
        {
            if (null == identity) throw new ArgumentNullException(nameof(identity));

            if (!uint.TryParse(identity.Key, NumberStyles.None, CultureInfo.InvariantCulture, out var result))
                throw new ArgumentException($"Key value {identity.Key} is not a uint32.", nameof(identity));
            if (result < 1)
                throw new ArgumentException($"uint32 key value {result} is out of range.", nameof(identity));

            return result;
        }

        /// <summary>
        /// Converts the <see cref="DomainEntityIdentity{T}"/> to a primitive key value used by a database.
        /// </summary>
        /// <typeparam name="T">a type of the <see cref="DomainEntity{T}"/> that the key is meant to identify</typeparam>
        /// <returns>a primitive key value for a database; null for none or zero</returns>
        /// <exception cref="ArgumentException">the key is not a uint32 (digits only)</exception>
        [DebuggerHidden]
        [DebuggerStepThrough]
        public static uint? AsNullableUInt<T>(this DomainEntityIdentity<T> identity)
        {
            if (null == identity || identity.Key.IsNullOrWhiteSpace()) return null;

            if (!uint.TryParse(identity.Key, NumberStyles.None, CultureInfo.InvariantCulture, out var result))
                throw new ArgumentException($"Key value {identity.Key} is not a uint32.", nameof(identity));

            if (result < 1) return null;

            return result;
        }

        /// <summary>
        /// Converts the <see cref="DomainEntityIdentity{T}"/> to a primitive key value used by a database.
        /// </summary>
        /// <typeparam name="T">a type of the <see cref="DomainEntity{T}"/> that the key is meant to identify</typeparam>
        /// <returns>a primitive key value for a database</returns>
        /// <exception cref="ArgumentException">the key is not a positive uint64 (digits only)</exception>
        [DebuggerHidden]
        [DebuggerStepThrough]
        public static ulong AsULong<T>(this DomainEntityIdentity<T> identity)
        {
            if (null == identity) throw new ArgumentNullException(nameof(identity));

            if (!ulong.TryParse(identity.Key, NumberStyles.None, CultureInfo.InvariantCulture, out var result))
                throw new ArgumentException($"Key value {identity.Key} is not a uint64.", nameof(identity));
            if (result < 1)
                throw new ArgumentException($"uint64 key value {result} is out of range.", nameof(identity));

            return result;
        }

        /// <summary>
        /// Converts the <see cref="DomainEntityIdentity{T}"/> to a primitive key value used by a database.
        /// </summary>
        /// <typeparam name="T">a type of the <see cref="DomainEntity{T}"/> that the key is meant to identify</typeparam>
        /// <returns>a primitive key value for a database; null for none or zero</returns>
        /// <exception cref="ArgumentException">the key is not a uint64 (digits only)</exception>
        [DebuggerHidden]
        [DebuggerStepThrough]
        public static ulong? AsNullableULong<T>(this DomainEntityIdentity<T> identity)
        {
            if (null == identity || identity.Key.IsNullOrWhiteSpace()) return null;

            if (!ulong.TryParse(identity.Key, NumberStyles.None, CultureInfo.InvariantCulture, out var result))
                throw new ArgumentException($"Key value {identity.Key} is not a uint64.", nameof(identity));

            if (result < 1) return null;

            return result;
        }

        /// <summary>
        /// Converts the <see cref="DomainEntityIdentity{T}"/> to a primitive key value used by a database.
        /// </summary>
        /// <typeparam name="T">a type of the <see cref="DomainEntity{T}"/> that the key is meant to identify</typeparam>
        /// <returns>a primitive key value for a database</returns>
        [DebuggerHidden]
        [DebuggerStepThrough]
        public static Guid AsGuid<T>(this DomainEntityIdentity<T> identity)
        {
            if (null == identity) throw new ArgumentNullException(nameof(identity));

            if (!Guid.TryParse(identity.Key, out var result) || result == Guid.Empty)
                throw new ArgumentException($"Key value {identity.Key} is not a Guid.", nameof(identity));

            return result;
        }

        /// <summary>
        /// Converts the <see cref="DomainEntityIdentity{T}"/> to a primitive key value used by a database.
        /// </summary>
        /// <typeparam name="T">a type of the <see cref="DomainEntity{T}"/> that the key is meant to identify</typeparam>
        /// <returns>a primitive key value for a database</returns>
        [DebuggerHidden]
        [DebuggerStepThrough]
        public static Guid? AsNullableGuid<T>(this DomainEntityIdentity<T> identity)
        {
            if (null == identity || identity.Key.IsNullOrWhiteSpace()) return null;

            if (!Guid.TryParse(identity.Key, out var result))
                throw new ArgumentException($"Key value {identity.Key} is not a Guid.", nameof(identity));

            if (result == Guid.Empty) return null;

            return result;
        }

        /// <summary>
        /// Gets a value indicating whether the value is a (potentially) valid primary key.
        /// </summary>
        /// <param name="value"></param>
        [DebuggerHidden]
        [DebuggerStepThrough]
        public static bool IsValidKey(this string value)
        {
            return !value.IsNullOrWhiteSpace();
        }

        /// <summary>
        /// Gets a value indicating whether the value is a (potentially) valid primary key.
        /// </summary>
        /// <param name="value"></param>
        [DebuggerHidden]
        [DebuggerStepThrough]
        public static bool IsValidKey(this int value)
        {
            return value > 0;
        }

        /// <summary>
        /// Gets a value indicating whether the value is a (potentially) valid primary key.
        /// </summary>
        /// <param name="value"></param>
        [DebuggerHidden]
        [DebuggerStepThrough]
        public static bool IsValidKey(this int? value)
        {
            return value.HasValue && value.Value > 0;
        }

        /// <summary>
        /// Gets a value indicating whether the value is a (potentially) valid primary key.
        /// </summary>
        /// <param name="value"></param>
        [DebuggerHidden]
        [DebuggerStepThrough]
        public static bool IsValidKey(this long value)
        {
            return value > 0;
        }

        /// <summary>
        /// Gets a value indicating whether the value is a (potentially) valid primary key.
        /// </summary>
        /// <param name="value"></param>
        [DebuggerHidden]
        [DebuggerStepThrough]
        public static bool IsValidKey(this long? value)
        {
            return value.HasValue && value.Value > 0;
        }

        /// <summary>
        /// Gets a value indicating whether the value is a (potentially) valid primary key.
        /// </summary>
        /// <param name="value">the key value</param>
        [DebuggerHidden]
        [DebuggerStepThrough]
        public static bool IsValidKey(this uint value)
        {
            return value > 0;
        }

        /// <summary>
        /// Gets a value indicating whether the value is a (potentially) valid primary key.
        /// </summary>
        /// <param name="value">the key value</param>
        [DebuggerHidden]
        [DebuggerStepThrough]
        public static bool IsValidKey(this uint? value)
        {
            return value.HasValue && value.Value > 0;
        }

        /// <summary>
        /// Gets a value indicating whether the value is a (potentially) valid primary key.
        /// </summary>
        /// <param name="value">the key value</param>
        [DebuggerHidden]
        [DebuggerStepThrough]
        public static bool IsValidKey(this ulong value)
        {
            return value > 0;
        }

        /// <summary>
        /// Gets a value indicating whether the value is a (potentially) valid primary key.
        /// </summary>
        /// <param name="value">the key value</param>
        [DebuggerHidden]
        [DebuggerStepThrough]
        public static bool IsValidKey(this ulong? value)
        {
            return value.HasValue && value.Value > 0;
        }

        /// <summary>
        /// Gets a value indicating whether the value is a (potentially) valid primary key.
        /// </summary>
        /// <param name="value"></param>
        [DebuggerHidden]
        [DebuggerStepThrough]
        public static bool IsValidKey(this Guid value)
        {
            return value != Guid.Empty;
        }

        /// <summary>
        /// Gets a value indicating whether the value is a (potentially) valid primary key.
        /// </summary>
        /// <param name="value"></param> 
        [DebuggerHidden]
        [DebuggerStepThrough]
        public static bool IsValidKey(this Guid? value)
        {
            return value.HasValue && value.Value != Guid.Empty;
        }
    }
}
