using Microsoft.Extensions.Options;
using XerifeTv.CMS.Modules.Abstractions.Repositories;
using XerifeTv.CMS.Modules.SiteWatched.Interfaces;
using XerifeTv.CMS.Shared.Database.MongoDB;

namespace XerifeTv.CMS.Modules.SiteWatched;

public sealed class MigrationRepository(IOptions<DBSettings> options)
    : BaseRepository<MigrationEntity>(ECollection.MIGRATIONS, options), IMigrationRepository
{
}
