using XerifeTv.CMS.Modules.Abstractions.Interfaces;

namespace XerifeTv.CMS.Modules.EpisodeIntro.Interfaces;

public interface IEpisodeIntroRepository : IBaseRepository<EpisodeIntroEntity>
{
    Task UpsertAsync(EpisodeIntroEntity entity);
}
