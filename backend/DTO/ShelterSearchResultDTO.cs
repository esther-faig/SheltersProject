using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DTO
{
    public class ShelterSearchResultDTO
    {
        //צד שרת שולח את נתוני המקלט הנבחר ונתוני החיפוש שלו כדי להציגם
        public int ShelterId { get; set; }
        public string Name { get; set; } = "";
        public string Address { get; set; } = "";
        public string ShelterType { get; set; } = "";
        public string City { get; set; } = "";
        public int? Floor { get; set; }
        public string? Apartment { get; set; }


        //המרחק מהמקלט למשתמש במטרים
        public double DistanceMeters { get; set; }
        //זמן הנסיעה מהמקלט למשתמש בשניות
        public int TravelTimeSeconds { get; set; }
        //רק למידע
        public int? MaxCapacity { get; set; }

        public double MatchScore { get; set; }  //0-100
        public bool IsRecommended { get; set; }             // הראשון ברשימה
        public bool IsEstimate { get; set; }                // true = הזמן הוא הערכה (Google לא היה זמין)

        public List<string> MatchReasons { get; set; } = new();  // הסברים למה זה מתאים
        //המאפינים שיש במקלט
        public List<ShelterFeatureDTO> Features { get; set; }

        // האם אפשר לתקן את מאפייני המקלט -מקלט שנטען מראש
        public bool IsImported { get; set; }

        public List<string> Files { get; set; } = new(); // תמונות או קבצים של המקלט

        public double Latitude { get; set; }
        public double Longitude { get; set; }
    }

}
