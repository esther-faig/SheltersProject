using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations;

namespace DTO
{
    public class UpdateShelterFeaturesDTO
    {
        // רק המאפיינים שהמשתמש רוצה לתקן (PreferenceId + האם קיים במקלט)
        [MinLength(1, ErrorMessage = "יש לסמן לפחות מאפיין אחד לעדכון")]
        public List<ShelterFeatureUpdateDTO> Features { get; set; } = new();
    }
}
