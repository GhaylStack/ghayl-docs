using System.Runtime.CompilerServices;
using GhaylDocs.Framework.Web.Modules;

[assembly: GhaylModule(typeof(GhaylDocs.Modules.Notifications.NotificationsModule), 750)]
[assembly: InternalsVisibleTo("Notifications.Tests")]
[assembly: InternalsVisibleTo("Integration.Tests")]
