using System.Runtime.CompilerServices;
using UnityEngine.Scripting;

// The UI filter installs itself, so the linker must keep this assembly even when the game uses none of its types.
[assembly: AlwaysLinkAssembly]
[assembly: InternalsVisibleTo("ErccDev.Foundation.Input.UGUI.Tests")]
