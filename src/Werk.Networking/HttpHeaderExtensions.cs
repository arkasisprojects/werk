namespace Werk.Networking;

/// <summary>
/// Provides HTTP header value sanitization helpers.
/// </summary>
public static partial class HttpHeaderExtensions
{
    extension(string @this)
    {
        /// <summary>
        /// Replaces characters outside printable ASCII (<c>0x20</c>–<c>0x7E</c>) with underscores (<c>'_'</c>), returning the original string when no replacement is required.
        /// </summary>
        /// <returns>The original string if all characters are printable ASCII; otherwise, a sanitized copy.</returns>
        public string ToSafeHeaderValue()
        {
            foreach (char character in @this)
            {
                if (character is < ' ' or > '~')
                {
                    return string.Create(@this.Length, @this, static (destination, source) =>
                    {
                        for (int index = 0; index < source.Length; index++)
                        {
                            char current = source[index];
                            destination[index] = current is >= ' ' and <= '~' ? current : '_';
                        }
                    });
                }
            }

            return @this;
        }
    }
}
