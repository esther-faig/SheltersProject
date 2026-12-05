using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DAL.Repositories
{
    public interface IShelterFeatureVoteRepository
    {
        List<ShelterFeatureVote> GetByShelterId(int shelterId);
        void Save(List<ShelterFeatureVote> toAdd, List<ShelterFeatureVote> toRemove);
    }
}
