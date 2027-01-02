using System;
using System.Collections.Generic;
using Werk.Primitives.Functional;

namespace Werk.Configuration;

public static partial class OptionsMonitorExtensions
{
    private sealed partial class ResultEqualityComparer<T>(IEqualityComparer<T> valueComparer)
        : IEqualityComparer<Result<T>>
    {
        public bool Equals(Result<T> x, Result<T> y)
        {
            bool xIsError = x.TryGetValue(out Exception? xError);
            bool yIsError = y.TryGetValue(out Exception? yError);

            if (xIsError || yIsError)
            {
                return xIsError
                    && yIsError
                    && EqualityComparer<Exception>.Default.Equals(xError, yError);
            }

            _ = x.TryGetValue(out T? xValue);
            _ = y.TryGetValue(out T? yValue);
            return valueComparer.Equals(xValue, yValue);
        }

        public int GetHashCode(Result<T> obj)
        {
            if (obj.TryGetValue(out Exception? error))
            {
                return HashCode.Combine(false, error);
            }

            _ = obj.TryGetValue(out T? value);
            return HashCode.Combine(true, value is null ? 0 : valueComparer.GetHashCode(value));
        }
    }
}
