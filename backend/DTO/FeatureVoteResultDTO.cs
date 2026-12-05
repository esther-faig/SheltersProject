using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DTO
{
    // תשובה להצעת תיקון מאפיינים במקלט ציבורי
    public class FeatureVoteResultDTO
    {
        public ShelterSearchResultDTO Shelter { get; set; } = null!;
        public string Message { get; set; } = "";
        public int VotesRequired { get; set; }
        public List<int> AppliedPreferenceIds { get; set; } = new();   // התעדכנו במקלט
        public List<int> PendingPreferenceIds { get; set; } = new();   // ממתינים להסכמת משתמשים נוספים
    }
}
