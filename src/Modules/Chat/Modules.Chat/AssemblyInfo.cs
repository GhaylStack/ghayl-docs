using System.Runtime.CompilerServices;
using GhaylDocs.Framework.Web.Modules;

[assembly: GhaylModule(typeof(GhaylDocs.Modules.Chat.ChatModule), 800)]
[assembly: InternalsVisibleTo("Chat.Tests")]
[assembly: InternalsVisibleTo("Integration.Tests")]
