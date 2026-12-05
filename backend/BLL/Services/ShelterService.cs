using AutoMapper;
using BLL.Exceptions;
using DAL;
using DAL.Repositories;
using DTO;

namespace BLL.Services
{
    public class ShelterService : IShelterService
    {
        private readonly IShelterRepository _repository;
        private readonly IPreferenceRepository _preferenceRepository;
        private readonly IUserRepository _userRepository;
        private readonly IAlertZoneService _alertZoneService;
        private readonly IMapper _mapper;
        private readonly IImageService _imageService;
        private readonly IAddressCheckService _addressCheck;
        private readonly IShelterFeatureVoteRepository _voteRepository;
        private const int MaxImages = 5;
        // כמה משתמשים שונים חייבים להסכים על אותו מאפיין כדי שיתעדכן במקלט הציבורי
        private const int VotesRequiredToUpdate = 3;
        private static string NormalizeApartment(string? a) => (a ?? "").Trim().ToLowerInvariant();

        // מקלט במרחק קטן מזה מהמיקום החדש נחשב "אולי אותו מקלט"
        private const double NearbyRadiusMeters = 30;
        private const int MaxNearbyToShow = 5;

        public ShelterService(
            IShelterRepository repository,
            IPreferenceRepository preferenceRepository,
            IUserRepository userRepository,
            IAlertZoneService alertZoneService,
            IMapper mapper,
            IImageService imageService,
            IAddressCheckService addressCheck,
            IShelterFeatureVoteRepository voteRepository)
        {
            _repository = repository;
            _preferenceRepository = preferenceRepository;
            _userRepository = userRepository;
            _alertZoneService = alertZoneService;
            _mapper = mapper;
            _imageService = imageService;
            _addressCheck = addressCheck;
            _voteRepository = voteRepository;
        }

        public List<ShelterSearchResultDTO> GetAll()
        {
            var shelters = _repository.Find(ShelterStatus.Approved, true);
            return _mapper.Map<List<ShelterSearchResultDTO>>(shelters);
        }

        public ShelterSearchResultDTO GetById(int id)
        {
            var shelter = _repository.GetById(id);
            if (shelter == null || shelter.Status != ShelterStatus.Approved || !shelter.IsActive)
                throw new NotFoundException($"מקלט {id} לא נמצא");

            return _mapper.Map<ShelterSearchResultDTO>(shelter);
        }

        public List<SharedShelterDTO> GetMyShelters(int userId)
        {
            return _mapper.Map<List<SharedShelterDTO>>(_repository.GetByUserId(userId));
        }

        public ShelterDetailsDTO GetMyShelter(int id, int userId)
        {
            // לא קיים או לא שלך: אותה תשובה
            var shelter = _repository.GetOwned(id, userId)
                ?? throw new NotFoundException($"מקלט {id} לא נמצא");
            return _mapper.Map<ShelterDetailsDTO>(shelter);
        }

        // אם אותה העדפה נשלחה כמה פעמים האחרונה קובעת, וכל ההעדפות חייבות להיות קיימות
        private List<ShelterFeatureUpdateDTO> GetValidFeatures(List<ShelterFeatureUpdateDTO> incoming)
        {
            var features = incoming
                .GroupBy(f => f.PreferenceId)
                .Select(g => g.Last())
                .ToList();

            var validIds = _preferenceRepository.GetAll().Select(p => p.PreferenceId).ToHashSet();
            if (features.Any(f => !validIds.Contains(f.PreferenceId)))
                throw new BusinessRuleException("אחת ההעדפות שנשלחו אינה קיימת במערכת. רעננו את הדף ונסו שוב.");
            return features;
        }

        // אם ידועה קומה או דירה לשני המקלטים והן שונות: בוודאות מקלט אחר
        private List<Shelter> FindSameSpotShelters(double latitude, double longitude, int? floor, string? apartment)
        {
            var box = GeoMath.BoundingBox(latitude, longitude, NearbyRadiusMeters);
            var apt = NormalizeApartment(apartment);

            return _repository.FindInBox(box.MinLat, box.MaxLat, box.MinLon, box.MaxLon)
                .Where(s => GeoMath.HaversineMeters(latitude, longitude, s.Latitude, s.Longitude) <= NearbyRadiusMeters)
                .Where(s => floor == null || s.Floor == null || s.Floor == floor)
                .Where(s =>
                {
                    var other = NormalizeApartment(s.Apartment);
                    return apt == "" || other == "" || apt == other;
                })
                .ToList();
        }

        // פרטיות: שם, כתובת וקומה של מקלט פרטי של משתמש אחר לא נחשפים
        private static List<NearbyShelterDTO> ToNearbyDtos(
            List<Shelter> shelters, double latitude, double longitude, int userId)
        {
            return shelters
                .Select(s => new
                {
                    Shelter = s,
                    Meters = GeoMath.HaversineMeters(latitude, longitude, s.Latitude, s.Longitude)
                })
                .OrderBy(x => x.Meters)
                .Take(MaxNearbyToShow)
                .Select(x =>
                {
                    bool visible = x.Shelter.IsImported || x.Shelter.CreatedByUserId == userId;
                    return new NearbyShelterDTO
                    {
                        Name = visible ? x.Shelter.Name : "מקלט ששיתף משתמש אחר",
                        Address = visible ? (x.Shelter.Address ?? "") : "",
                        ShelterType = x.Shelter.ShelterType,
                        Floor = visible ? x.Shelter.Floor : null,
                        Apartment = visible ? x.Shelter.Apartment : null,
                        DistanceMeters = Math.Round(x.Meters),
                        DetailsVisible = visible
                    };
                })
                .ToList();
        }

        public AddShelterResultDTO Add(int userId, ShelterRequestDTO dto)
        {
            // כל הבדיקות לפני שמירת קבצים, כדי לא לשמור תמונות בשביל מקלט שלא יישמר
            if (!_userRepository.Exists(userId))
                throw new NotFoundException($"משתמש {userId} לא נמצא");

            var features = GetValidFeatures(dto.Features);

            if (dto.ImageFiles.Count > MaxImages)
                throw new BusinessRuleException($"אפשר להעלות עד {MaxImages} תמונות");
            _addressCheck.EnsureMatches(dto.Address, dto.City, dto.Latitude, dto.Longitude);
            var sameSpot = FindSameSpotShelters(dto.Latitude, dto.Longitude, dto.Floor, dto.Apartment);

            if (sameSpot.Any(s => s.CreatedByUserId == userId && !s.IsImported
                                  && s.Floor == dto.Floor
                                  && NormalizeApartment(s.Apartment) == NormalizeApartment(dto.Apartment)))
                throw new ConflictException(
                    "כבר שיתפת מקלט באותו מבנה, באותה קומה ובאותה דירה. אפשר לערוך אותו מהפרופיל, ואין צורך לשתף אותו שוב.");
            // מקלט של מישהו אחר (או ציבורי) באותו מקום: אזהרה, ושום דבר לא נשמר עד שהמשתמש מאשר
            if (!dto.ConfirmDuplicate && sameSpot.Count > 0)
            {
                return new AddShelterResultDTO
                {
                    Saved = false,
                    NearbyShelters = ToNearbyDtos(sameSpot, dto.Latitude, dto.Longitude, userId),
                    Message = "נמצא מקלט קיים במרחק של מטרים בודדים מהמיקום שסימנת, באותה קומה או בקומה שלא ידועה. " +
                              "ייתכן שזה אותו מקלט. אם מדובר בדירה אחרת באותו מבנה, אפשר לשתף בכל זאת."
                };
            }

            var shelter = _mapper.Map<DAL.Shelter>(dto);
            shelter.ShelterFeatures = _mapper.Map<List<ShelterFeature>>(features);
            shelter.CreatedByUserId = userId;
            shelter.Status = ShelterStatus.Pending;
            shelter.IsActive = true;
            shelter.AlertZoneId = _alertZoneService.FindZoneIdByLocation(dto.Latitude, dto.Longitude);

            var saved = new List<string>();
            // try/catch מקומי: כאן עושים משהו עם השגיאה (מוחקים קבצים יתומים) וממשיכים לזרוק
            try
            {
                foreach (var file in dto.ImageFiles)
                    saved.Add(_imageService.Save(file));
                shelter.Files = saved;

                var details = _mapper.Map<ShelterDetailsDTO>(_repository.Add(shelter));
                return new AddShelterResultDTO { Saved = true, Shelter = details };
            }
            catch
            {
                foreach (var name in saved) _imageService.Delete(name);   // לא משאירים קבצים יתומים
                throw;
            }
        }

        public ShelterDetailsDTO Update(int id, int userId, ShelterRequestDTO dto)
        {
            var shelter = _repository.GetOwned(id, userId)
                ?? throw new NotFoundException($"מקלט {id} לא נמצא");   // לא קיים או לא שלך

            var features = GetValidFeatures(dto.Features);

            var keep = dto.ExistingFiles.Where(f => shelter.Files.Contains(f)).Distinct().ToList();
            var removed = shelter.Files.Except(keep).ToList();
            if (keep.Count + dto.ImageFiles.Count > MaxImages)
                throw new BusinessRuleException($"אפשר להעלות עד {MaxImages} תמונות");

            // שינוי מיקום: מחשבים אזור מחדש
            bool locationChanged = shelter.Latitude != dto.Latitude || shelter.Longitude != dto.Longitude;
            bool addressChanged =
                !string.Equals((shelter.Address ?? "").Trim(), (dto.Address ?? "").Trim(), StringComparison.Ordinal) ||
                !string.Equals((shelter.City ?? "").Trim(), (dto.City ?? "").Trim(), StringComparison.Ordinal);

            // בדיקת התאמה בין כתובת לקואורדינטות: רק כשהן השתנו, וכל הבדיקות לפני שמירת תמונות
            if (locationChanged || addressChanged)
                _addressCheck.EnsureMatches(dto.Address, dto.City, dto.Latitude, dto.Longitude);

            if (locationChanged)
                shelter.AlertZoneId = _alertZoneService.FindZoneIdByLocation(dto.Latitude, dto.Longitude);

            // חזרה לאישור מנהל רק כשהכתובת או המיקום השתנו. שינוי שם, מאפיינים, תמונות וקיבולת לא משנה סטטוס
            if (!shelter.IsImported && (locationChanged || addressChanged))
            {
                shelter.Status = ShelterStatus.Pending;
                shelter.RejectionReason = null;
            }

            // רק שדות שמותר לערוך. הסטטוס, הבעלים ו-IsActive לא נדרסים
            shelter.Name = dto.Name;
            shelter.ShelterType = dto.ShelterType;
            shelter.Address = dto.Address;
            shelter.City = dto.City;
            shelter.Latitude = dto.Latitude;
            shelter.Longitude = dto.Longitude;
            shelter.MaxCapacity = dto.MaxCapacity;
            shelter.Floor = dto.Floor;
            shelter.Apartment = string.IsNullOrWhiteSpace(dto.Apartment) ? null : dto.Apartment.Trim();

            // מאפיינים: מסירים מה שנעלם, מעדכנים קיים, מוסיפים חדש.
            // נעשה לפני השמירה, כדי שהכול יישמר באותה פעולה
            var incomingIds = features.Select(f => f.PreferenceId).ToHashSet();

            foreach (var old in shelter.ShelterFeatures.Where(f => !incomingIds.Contains(f.PreferenceId)).ToList())
                shelter.ShelterFeatures.Remove(old);

            foreach (var f in features)
            {
                var existing = shelter.ShelterFeatures.FirstOrDefault(x => x.PreferenceId == f.PreferenceId);
                if (existing != null)
                    existing.IsAvailable = f.IsAvailable;
                else
                    shelter.ShelterFeatures.Add(new ShelterFeature { PreferenceId = f.PreferenceId, IsAvailable = f.IsAvailable });
            }

            var newFiles = new List<string>();
            ShelterDetailsDTO result;
            try
            {
                foreach (var file in dto.ImageFiles)
                    newFiles.Add(_imageService.Save(file));

                shelter.Files = keep.Concat(newFiles).ToList();   // הישנים שנשמרו + החדשים

                result = _mapper.Map<ShelterDetailsDTO>(_repository.Update(shelter));
            }
            catch
            {
                foreach (var name in newFiles) _imageService.Delete(name);   // השמירה נכשלה: מוחקים את החדשים
                throw;
            }

            // מוחקים את הישנים רק אחרי ששמירה במסד הצליחה
            foreach (var name in removed) _imageService.Delete(name);

            return result;
        }

        public ShelterDetailsDTO UpdateAvailability(int id, int userId, UpdateShelterAvailabilityDTO dto)
        {
            var shelter = _repository.GetOwned(id, userId)
                ?? throw new NotFoundException($"מקלט {id} לא נמצא");

            shelter.IsActive = dto.IsActive;

            return _mapper.Map<ShelterDetailsDTO>(_repository.Update(shelter));
        }

        public void Delete(int id, int userId)
        {
            // מחפשים מקלט עם המספר הזה *וגם* של המשתמש המחובר
            var shelter = _repository.GetOwned(id, userId)
                ?? throw new NotFoundException($"מקלט {id} לא נמצא");

            var files = shelter.Files.ToList();
            _repository.Delete(id);
            foreach (var f in files) _imageService.Delete(f);
        }

        public List<AdminShelterDTO> GetByStatus(string? status)
        {
            // הערך כבר אומת ב-Controller (RegularExpression), לכן ההמרה בטוחה
            ShelterStatus? parsed = string.IsNullOrWhiteSpace(status)
                ? null
                : Enum.Parse<ShelterStatus>(status);

            return _mapper.Map<List<AdminShelterDTO>>(_repository.Find(parsed, null));
        }

        public ShelterDetailsDTO UpdateStatus(int id, UpdateShelterStatusDTO dto)
        {
            // טוענים את המקלט (עם מעקב) כדי שאפשר יהיה לשנות אותו ולשמור
            var shelter = _repository.GetById(id)
                ?? throw new NotFoundException($"מקלט {id} לא נמצא");

            // כלל עסקי (בודקים לפני המיפוי): דחייה חייבת סיבה
            if (dto.Status == nameof(ShelterStatus.Rejected) && string.IsNullOrWhiteSpace(dto.RejectionReason))
                throw new BusinessRuleException("בדחיית מקלט חובה לציין סיבה");

            // AutoMapper ממיר את הטקסט לסטטוס ומעתיק גם את סיבת הדחייה על המקלט הקיים
            _mapper.Map(dto, shelter);

            // סיבת דחייה נשמרת רק למקלט שנדחה (אישור או חזרה להמתנה מנקים אותה)
            if (shelter.Status != ShelterStatus.Rejected)
                shelter.RejectionReason = null;

            return _mapper.Map<ShelterDetailsDTO>(_repository.Update(shelter));
        }

        public FeatureVoteResultDTO UpdateImportedFeatures(int id, int userId, UpdateShelterFeaturesDTO dto)
        {
            var shelter = _repository.GetById(id)
                ?? throw new NotFoundException($"מקלט {id} לא נמצא");

            // רק מקלט מיובא, מאושר ופעיל. מקלט ששיתף משתמש נעול לכל מי שאינו הבעלים
            if (!shelter.IsImported || shelter.Status != ShelterStatus.Approved || !shelter.IsActive)
                throw new BusinessRuleException("אפשר להציע תיקון למאפיינים רק במקלט ציבורי מאושר");

            if (!_userRepository.Exists(userId))
                throw new NotFoundException($"משתמש {userId} לא נמצא");

            var features = GetValidFeatures(dto.Features);
            var votes = _voteRepository.GetByShelterId(id);
            var toAdd = new List<ShelterFeatureVote>();
            var toRemove = new List<ShelterFeatureVote>();
            var voted = new List<int>();     // מאפיינים שהמשתמש הצביע עליהם עכשיו
            var applied = new List<int>();   // מאפיינים שהגיעו ל-3 הסכמות ועודכנו במקלט
            var now = DateTime.UtcNow;

            // שלב 1: רישום ההצבעה של המשתמש הזה
            foreach (var f in features)
            {
                var currentValue = shelter.ShelterFeatures
                    .FirstOrDefault(x => x.PreferenceId == f.PreferenceId)?.IsAvailable;
                var mine = votes.FirstOrDefault(v => v.PreferenceId == f.PreferenceId && v.UserId == userId);

                // המשתמש מסכים עם הערך הנוכחי: אין מה להציע, והצעה קודמת שלו (שונה) מתבטלת
                if (currentValue == f.IsAvailable)
                {
                    if (mine != null) { toRemove.Add(mine); votes.Remove(mine); }
                    continue;
                }

                if (mine != null)
                {
                    mine.IsAvailable = f.IsAvailable;   // שינוי הצבעה קודמת של אותו משתמש
                    mine.UpdatedAt = now;
                }
                else
                {
                    var vote = new ShelterFeatureVote
                    {
                        ShelterId = id,
                        PreferenceId = f.PreferenceId,
                        UserId = userId,
                        IsAvailable = f.IsAvailable,
                        UpdatedAt = now
                    };
                    votes.Add(vote);
                    toAdd.Add(vote);
                }
                voted.Add(f.PreferenceId);
            }

            // שלב 2: האם אחד הערכים הגיע לסף הסכמה, ויש לו יותר הצבעות מהערך ההפוך
            foreach (var preferenceId in voted)
            {
                var forFeature = votes.Where(v => v.PreferenceId == preferenceId).ToList();
                int yes = forFeature.Count(v => v.IsAvailable);
                int no = forFeature.Count - yes;

                bool? winner =
                    yes >= VotesRequiredToUpdate && yes > no ? true :
                    no >= VotesRequiredToUpdate && no > yes ? false :
                    null;

                if (winner == null) continue;

                var existing = shelter.ShelterFeatures.FirstOrDefault(x => x.PreferenceId == preferenceId);
                if (existing != null)
                    existing.IsAvailable = winner;
                else
                    shelter.ShelterFeatures.Add(new ShelterFeature { PreferenceId = preferenceId, IsAvailable = winner });

                applied.Add(preferenceId);

                // מאפסים את ההצבעות של המאפיין, כדי ששינוי עתידי ידרוש שוב 3 הסכמות חדשות
                foreach (var v in forFeature)
                    if (!toAdd.Remove(v)) toRemove.Add(v);
            }

            // שמירה אחת: גם ההצבעות וגם שינוי המאפיינים (המקלט נטען עם מעקב באותו context)
            _voteRepository.Save(toAdd, toRemove);

            var fresh = _repository.GetById(id)!;   // טעינה מחדש, כדי שגם שמות המאפיינים יהיו מעודכנים
            var pending = voted.Except(applied).ToList();

            string message =
                voted.Count == 0
                    ? "לא שינית אף מאפיין: מה שסימנת כבר מופיע כך במקלט."
                : pending.Count == 0
                    ? "תודה! מספיק משתמשים הסכימו, והמאפיינים עודכנו במקלט."
                : applied.Count == 0
                    ? $"ההצעה שלך נקלטה. מאפיין מתעדכן במקלט רק אחרי ש-{VotesRequiredToUpdate} משתמשים שונים מסכימים עליו."
                : $"תודה! חלק מהמאפיינים עודכנו במקלט, והשאר ממתינים להסכמה של משתמשים נוספים (נדרשים {VotesRequiredToUpdate}).";

            return new FeatureVoteResultDTO
            {
                Shelter = _mapper.Map<ShelterSearchResultDTO>(fresh),
                Message = message,
                VotesRequired = VotesRequiredToUpdate,
                AppliedPreferenceIds = applied,
                PendingPreferenceIds = pending
            };
        }

        public List<ShelterSearchResultDTO> SearchByCity(string city, int max)
    => _mapper.Map<List<ShelterSearchResultDTO>>(_repository.SearchByCity(city, max));
    }
}