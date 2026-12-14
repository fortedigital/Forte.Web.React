#if NET48
// Polyfill required to use `init` accessors when targeting .NET Framework.
namespace System.Runtime.CompilerServices;

internal static class IsExternalInit
{
}
#endif
