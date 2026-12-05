using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DAL.Repositories
{
    public class ShelterFeatureVoteRepository : IShelterFeatureVoteRepository
    {
        private readonly DB_Shelters _context;

        public ShelterFeatureVoteRepository(DB_Shelters context)
        {
            _context = context;
        }

        // עם מעקב: שינוי הצבעה קיימת נשמר ב-Save
        public List<ShelterFeatureVote> GetByShelterId(int shelterId)
        {
            return _context.ShelterFeatureVote
                .Where(v => v.ShelterId == shelterId)
                .ToList();
        }

        // שמירה אחת לכל השינויים, כולל שינויי המאפיינים שנעשו על המקלט שנטען באותו context
        public void Save(List<ShelterFeatureVote> toAdd, List<ShelterFeatureVote> toRemove)
        {
            _context.ShelterFeatureVote.RemoveRange(toRemove);
            _context.ShelterFeatureVote.AddRange(toAdd);
            _context.SaveChanges();
        }
    }
}
