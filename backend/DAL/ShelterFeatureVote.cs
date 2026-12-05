using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DAL
{
    // הצעת תיקון של משתמש למאפיין במקלט ציבורי. משתמש אחד = הצבעה אחת לכל מאפיין במקלט
    public class ShelterFeatureVote
    {
        public int ShelterFeatureVoteId { get; set; }

        public int ShelterId { get; set; }
        public Shelter Shelter { get; set; } = null!;

        public int PreferenceId { get; set; }
        public Preference Preference { get; set; } = null!;

        public int UserId { get; set; }
        public User User { get; set; } = null!;

        public bool IsAvailable { get; set; }
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
