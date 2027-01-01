// File: MathWorldAPI/Helpers/LanguageHelper.cs

using System.Globalization;

namespace MathWorldAPI.Helpers
{
    /// <summary>
    /// Manages multilingual messages and standardized API responses.
    /// </summary>
    public static class LanguageHelper
    {
        /// <summary>
        /// Centralized Arabic and English application messages.
        /// </summary>
        private static readonly Dictionary<
            string,
            (string Ar, string En)> Messages = new()
        {
            // ==================== Authentication Messages ====================

            {
                "EmailAlreadyExists",
                (
                    "البريد الإلكتروني مستخدم بالفعل",
                    "Email already exists"
                )
            },
            {
                "InvalidCredentials",
                (
                    "البريد الإلكتروني أو كلمة المرور غير صحيحة",
                    "Invalid email or password"
                )
            },
            {
                "RegistrationSuccess",
                (
                    "تم التسجيل بنجاح",
                    "Registration successful"
                )
            },
            {
                "LoginSuccess",
                (
                    "تم تسجيل الدخول بنجاح",
                    "Login successful"
                )
            },
            {
                "AccountDeactivated",
                (
                    "الحساب معطل. يرجى التواصل مع الدعم.",
                    "Account deactivated. Please contact support."
                )
            },
            {
                "SocialAccountLinkRequired",
                (
                    "هذا البريد مسجل مسبقاً. سجّل الدخول بالطريقة القديمة أولاً، ثم اربط حساب Google أو Facebook من إعدادات الحساب.",
                    "An account already uses this email. Sign in with your existing method, then link the social provider from account settings."
                )
            },
            {
                "SocialAccountAlreadyLinked",
                (
                    "هذا الحساب الاجتماعي مربوط بحساب آخر، أو تم ربط حساب مختلف من نفس الخدمة.",
                    "This provider identity is already linked to another account, or a different identity is linked for this provider."
                )
            },
            {
                "SocialAccountLinked",
                (
                    "تم ربط الحساب الاجتماعي بنجاح",
                    "Social provider linked successfully"
                )
            },
            {
                "InvalidGoogleToken",
                (
                    "رمز Google غير صالح",
                    "Invalid Google token"
                )
            },
            {
                "InvalidFacebookToken",
                (
                    "رمز Facebook غير صالح",
                    "Invalid Facebook token"
                )
            },
            {
                "Unauthorized",
                (
                    "غير مصرح لك بالوصول",
                    "Unauthorized access"
                )
            },

            { "CaptchaVerificationFailed", ("تعذر التحقق من أنك مستخدم حقيقي. أعد المحاولة.", "Human verification failed. Please try again.") },
            { "CaptchaRequired", ("مطلوب إكمال التحقق الأمني قبل المحاولة مرة أخرى.", "Security verification is required before trying again.") },
            { "CaptchaInvalid", ("انتهت صلاحية التحقق الأمني أو أنه غير صالح. أعد المحاولة.", "Security verification expired or invalid. Please try again.") },
            { "CaptchaUnavailable", ("التحقق الأمني غير متاح حالياً. حاول بعد دقيقة.", "Security verification is temporarily unavailable. Try again in a minute.") },
            { "AuthRateLimited", ("تم إيقاف المحاولات مؤقتاً بسبب تكرار المحاولة. انتظر قليلاً ثم أعد المحاولة.", "Sign-in attempts are temporarily paused. Wait a moment and try again.") },
            { "PasswordChanged", ("تم تغيير كلمة المرور. سجّل الدخول مجدداً.", "Password changed. Please sign in again.") },
            { "InvalidCurrentPassword", ("كلمة المرور الحالية غير صحيحة", "Current password is incorrect") },
            { "InvalidNewPassword", ("اختر كلمة مرور جديدة من 12 حرفاً على الأقل وبحد أقصى 72 بايت", "Choose a new password with at least 12 characters and no more than 72 UTF-8 bytes") },
            { "PasswordMustDiffer", ("يجب أن تختلف كلمة المرور الجديدة عن الحالية", "The new password must differ from the current password") },
            { "SessionChanged", ("تغيّرت جلسة الحساب. سجّل الدخول مجدداً.", "The account session has changed. Sign in again.") },

            { "RecoveryEmailNotRegistered", ("البريد الإلكتروني غير مستخدم في المنصة.", "This email is not registered on the platform.") },
            { "RecoveryInvalidEmail", ("أدخل بريداً إلكترونياً صالحاً.", "Enter a valid email address.") },
            { "RecoveryTemporarilyUnavailable", ("استعادة كلمة المرور غير متاحة حالياً. حاول لاحقاً.", "Password recovery is temporarily unavailable. Try again later.") },
            { "PasswordRecoveryRequested", ("إذا كان الحساب مؤهلاً للاستعادة ستصلك رسالة على بريدك.", "If the account is eligible for recovery, you will receive an email.") },
            { "InvalidResetToken", ("رابط استعادة كلمة المرور غير صالح أو منتهي. اطلب رابطاً جديداً.", "The recovery link is invalid or expired. Request a new link.") },
            { "PasswordResetSuccess", ("تم تعيين كلمة المرور. سجّل الدخول مجدداً.", "Password reset successful. Please sign in again.") },
            // ==================== Problem Messages ====================

            {
                "LearningStageRequired",
                (
                    "اختر مرحلتك التعليمية أولاً لعرض رحلتك.",
                    "Choose your learning stage to view your journey."
                )
            },
            {
                "ProblemNotFound",
                (
                    "المسألة غير موجودة",
                    "Problem not found"
                )
            },
            {
                "DuplicateProblemQuestion",
                (
                    "هذه المسألة موجودة بالفعل في المرحلة التعليمية نفسها. اختر فكرة تدريبية مختلفة بدلاً من تكرار السؤال.",
                    "An identical question already exists in this educational stage. Please add a different practice problem."
                )
            },
            {
                "ProblemCreated",
                (
                    "تمت إضافة المسألة بنجاح",
                    "Problem created successfully"
                )
            },
            {
                "ProblemUpdated",
                (
                    "تم تحديث المسألة بنجاح",
                    "Problem updated successfully"
                )
            },
            {
                "ProblemDeleted",
                (
                    "تم حذف المسألة بنجاح",
                    "Problem deleted successfully"
                )
            },
            {
                "ProblemHasStudentAttempts",
                (
                    "لا يمكن تعديل المسألة بعد إجابة الطلاب عليها. أنشئ مسألة جديدة للحفاظ على سجلهم.",
                    "This problem has student attempts. Create a new problem to preserve their history."
                )
            },
            {
                "ProblemHasStudentHistory",
                (
                    "لا يمكن حذف المسألة لأن الطلاب حفظوها أو أرسلوا إجابات عليها.",
                    "Cannot delete a problem linked to student answers, progress, or favorites."
                )
            },
            {
                "OptionsCountError",
                (
                    "يجب إدخال 4 خيارات بالضبط",
                    "You must enter exactly 4 options"
                )
            },
            {
                "CorrectOptionError",
                (
                    "يجب وجود إجابة صحيحة واحدة فقط",
                    "There must be exactly one correct answer"
                )
            },
            {
                "AnswerCorrect",
                (
                    "✅ أحسنت! إجابتك صحيحة",
                    "✅ Excellent! Your answer is correct"
                )
            },
            {
                "AnswerWrong",
                (
                    "❌ إجابتك غير صحيحة. حاول مرة أخرى للاستفادة من التدريب",
                    "❌ Your answer is incorrect. Try again to benefit from the training"
                )
            },
            {
                "CategoryLocked",
                (
                    "هذه الفئة متاحة لمشتركي Premium. أول فئتين من كل مرحلة مفتوحتان مجاناً.",
                    "This category requires Premium. The first two categories in each stage are free."
                )
            },
            {
                "DailyQuotaExceeded",
                (
                    "استهلكت 10 مسائل جديدة لهذا المستوى اليوم. يمكنك إعادة تدريب المسائل السابقة أو الانتظار إلى منتصف الليل بتوقيت UTC أو الترقية إلى Premium.",
                    "You've used 10 new problems in this stage today. You can retry previous problems, wait until midnight UTC, or upgrade to Premium."
                )
            },
            {
                "TrainingAnswerCorrect",
                (
                    "✅ إجابتك التدريبية صحيحة وتم حفظ تقدمك",
                    "✅ Your training answer is correct and your progress was saved"
                )
            },
            {
                "TrainingAnswerWrong",
                (
                    "❌ إجابتك التدريبية غير صحيحة. حاول مرة أخرى",
                    "❌ Your training answer is incorrect. Try again"
                )
            },
            {
                "AttemptHistoryRetrieved",
                (
                    "تم جلب سجل المحاولات بنجاح",
                    "Attempt history retrieved successfully"
                )
            },
            {
                "ErrorNotebookRetrieved",
                (
                    "تم جلب دفتر الأخطاء بنجاح",
                    "Error notebook retrieved successfully"
                )
            },
            {
                "ProblemArchivedFromErrorNotebook",
                (
                    "تمت أرشفة المسألة من دفتر الأخطاء",
                    "Problem archived from the error notebook"
                )
            },
            {
                "ProblemRestoredToErrorNotebook",
                (
                    "تمت استعادة المسألة إلى دفتر الأخطاء",
                    "Problem restored to the error notebook"
                )
            },
            {
                "ProblemNotInErrorNotebook",
                (
                    "المسألة غير موجودة في دفتر الأخطاء",
                    "Problem is not in the error notebook"
                )
            },
            {
                "AlreadySolved",
                (
                    "لقد قمت بحل هذه المسألة مسبقاً",
                    "You have already solved this problem"
                )
            },
            {
                "OnlyOneAttemptAllowed",
                (
                    "لقد استنفدت محاولتك. يسمح بمحاولة واحدة فقط لحل كل مسألة",
                    "You have exhausted your attempt. Only one attempt is allowed per problem"
                )
            },
            {
                "ProblemAlreadyAttempted",
                (
                    "تم إرسال إجابة لهذه المسألة مسبقاً",
                    "An answer has already been submitted for this problem"
                )
            },
            {
                "RequiresLogin",
                (
                    "🔐 سجل دخولك أو أنشئ حساباً مجاناً لحل هذه المسألة",
                    "🔐 Please login or create a free account to solve this problem"
                )
            },
            {
                "OptionNotFound",
                (
                    "الخيار المحدد غير موجود",
                    "Selected option not found"
                )
            },

            // ==================== Category Messages ====================

            {
                "CategoryNotFound",
                (
                    "التصنيف غير موجود",
                    "Category not found"
                )
            },
            {
                "CategoryCreated",
                (
                    "تمت إضافة التصنيف بنجاح",
                    "Category created successfully"
                )
            },
            {
                "CategoryUpdated",
                (
                    "تم تحديث التصنيف بنجاح",
                    "Category updated successfully"
                )
            },
            {
                "CategoryDeleted",
                (
                    "تم حذف التصنيف بنجاح",
                    "Category deleted successfully"
                )
            },
            {
                "CategoryHasProblems",
                (
                    "لا يمكن حذف التصنيف لوجود مسائل تابعة له",
                    "Cannot delete category because it has associated problems"
                )
            },

            // ==================== Educational Stage Messages ====================

            {
                "InvalidAnalyticsWindow",
                (
                    "فترة الإحصائيات غير صالحة. اختر من 1 إلى 365 يومًا.",
                    "Invalid analytics window. Choose from 1 to 365 days."
                )
            },
            {
                "StageNotFound",
                (
                    "المرحلة الدراسية غير موجودة",
                    "Educational stage not found"
                )
            },
            {
                "StageCreated",
                (
                    "تمت إضافة المرحلة بنجاح",
                    "Stage created successfully"
                )
            },
            {
                "StageUpdated",
                (
                    "تم تحديث المرحلة بنجاح",
                    "Stage updated successfully"
                )
            },
            {
                "StageDeleted",
                (
                    "تم حذف المرحلة بنجاح",
                    "Stage deleted successfully"
                )
            },
            {
                "StageHasProblems",
                (
                    "لا يمكن حذف المرحلة لوجود تصنيفات أو مسائل تابعة لها",
                    "Cannot delete stage because it has associated categories or problems"
                )
            },

            // ==================== User Messages ====================

            {
                "PremiumRequiredForSolution",
                (
                    "معاينة الحل قبل الإجابة متاحة فقط لمشتركي Premium.",
                    "Previewing the solution before answering requires Premium."
                )
            },
            {
                "InvalidSubscriptionType",
                (
                    "نوع الاشتراك يجب أن يكون Free أو Premium.",
                    "Subscription type must be Free or Premium."
                )
            },
            {
                "InvalidLearnerFilters",
                (
                    "معايير البحث أو التصفية أو التصفح غير صالحة.",
                    "Invalid learner search, filters or pagination."
                )
            },
            {
                "UserNotFound",
                (
                    "المستخدم غير موجود",
                    "User not found"
                )
            },
            {
                "UserUpdated",
                (
                    "تم تحديث المستخدم بنجاح",
                    "User updated successfully"
                )
            },
            {
                "UserDeleted",
                (
                    "تم حذف المستخدم بنجاح",
                    "User deleted successfully"
                )
            },
            {
                "UserActivated",
                (
                    "تم تفعيل المستخدم بنجاح",
                    "User activated successfully"
                )
            },
            {
                "UserDeactivated",
                (
                    "تم تعطيل المستخدم بنجاح",
                    "User deactivated successfully"
                )
            },
            {
                "CannotDeleteAdmin",
                (
                    "لا يمكن حذف المستخدم الرئيسي",
                    "Cannot delete the main admin user"
                )
            },

            // ==================== Favorite Messages ====================

            {
                "AddedToFavorites",
                (
                    "تمت الإضافة إلى المفضلة",
                    "Added to favorites"
                )
            },
            {
                "RemovedFromFavorites",
                (
                    "تمت الإزالة من المفضلة",
                    "Removed from favorites"
                )
            },

            // ==================== Search Messages ====================

            {
                "SearchQueryEmpty",
                (
                    "الرجاء إدخال نص البحث",
                    "Please enter search text"
                )
            },
            {
                "NoResultsFound",
                (
                    "لا توجد نتائج مطابقة لبحثك",
                    "No results found for your search"
                )
            },

            // ==================== General Messages ====================

            {
                "Success",
                (
                    "تمت العملية بنجاح",
                    "Operation completed successfully"
                )
            },
            {
                "UnexpectedError",
                (
                    "حدث خطأ غير متوقع",
                    "An unexpected error occurred"
                )
            },
            {
                "ServerError",
                (
                    "حدث خطأ في الخادم",
                    "Internal server error"
                )
            },
            {
                "BadRequest",
                (
                    "طلب غير صالح",
                    "Bad request"
                )
            },
            {
                "NotFound",
                (
                    "المورد غير موجود",
                    "Resource not found"
                )
            },
            {
                "ValidationError",
                (
                    "خطأ في التحقق من البيانات",
                    "Validation error"
                )
            },
            {
                "Conflict",
                (
                    "حدث تعارض أثناء حفظ البيانات",
                    "A conflict occurred while saving the data"
                )
            },
            {
                "RateLimitExceeded",
                (
                    "تم إرسال طلبات كثيرة. حاول لاحقاً.",
                    "Too many requests. Please try again later."
                )
            },
            {
                "InvalidImage",
                (
                    "ملف الصورة غير صالح",
                    "The image file is invalid"
                )
            }
        };

        /// <summary>
        /// Native Dutch system API messages matching Messages keys.
        /// Keeps the 5 approved NL-022 strings verbatim; falls back to English if a key is absent.
        /// </summary>
        private static readonly Dictionary<string, string> DutchMessages = new(StringComparer.Ordinal)
        {
            // ==================== Authentication Messages ====================
            ["EmailAlreadyExists"] = "Dit e-mailadres is al in gebruik.",
            ["InvalidCredentials"] = "Ongeldig e-mailadres of wachtwoord.",
            ["RegistrationSuccess"] = "Registratie geslaagd.",
            ["LoginSuccess"] = "Inloggen geslaagd.",
            ["AccountDeactivated"] = "Account is gedeactiveerd. Neem contact op met ondersteuning.",
            ["SocialAccountLinkRequired"] = "Er bestaat al een account met dit e-mailadres. Log eerst in met je bestaande methode en koppel daarna de sociale aanbieder via de accountinstellingen.",
            ["SocialAccountAlreadyLinked"] = "Deze identiteit is al gekoppeld aan een ander account, of er is een andere identiteit gekoppeld voor deze aanbieder.",
            ["SocialAccountLinked"] = "Sociale aanbieder succesvol gekoppeld.",
            ["InvalidGoogleToken"] = "Ongeldig Google-token.",
            ["InvalidFacebookToken"] = "Ongeldig Facebook-token.",
            ["Unauthorized"] = "Geen toegang.",
            ["CaptchaVerificationFailed"] = "Menselijke verificatie mislukt. Probeer het opnieuw.",
            ["CaptchaRequired"] = "Beveiligingsverificatie is vereist voordat je het opnieuw probeert.",
            ["CaptchaInvalid"] = "Beveiligingsverificatie is verlopen of ongeldig. Probeer het opnieuw.",
            ["CaptchaUnavailable"] = "Beveiligingsverificatie is tijdelijk niet beschikbaar. Probeer het over een minuut opnieuw.",
            ["AuthRateLimited"] = "Inlogpogingen zijn tijdelijk gepauzeerd. Wacht even en probeer het opnieuw.",
            ["PasswordChanged"] = "Wachtwoord gewijzigd. Log opnieuw in.",
            ["InvalidCurrentPassword"] = "Het huidige wachtwoord is onjuist.",
            ["InvalidNewPassword"] = "Kies een nieuw wachtwoord van minimaal 12 tekens en maximaal 72 UTF-8-bytes.",
            ["PasswordMustDiffer"] = "Het nieuwe wachtwoord moet verschillen van het huidige wachtwoord.",
            ["SessionChanged"] = "De accountsessie is gewijzigd. Log opnieuw in.",
            ["RecoveryEmailNotRegistered"] = "Dit e-mailadres is niet geregistreerd op het platform.",
            ["RecoveryInvalidEmail"] = "Voer een geldig e-mailadres in.",
            ["RecoveryTemporarilyUnavailable"] = "Wachtwoordherstel is tijdelijk niet beschikbaar. Probeer het later opnieuw.",
            ["PasswordRecoveryRequested"] = "Als het account in aanmerking komt voor herstel, ontvang je een e-mail.",
            ["InvalidResetToken"] = "De herstellink is ongeldig of verlopen. Vraag een nieuwe link aan.",
            ["PasswordResetSuccess"] = "Wachtwoord opnieuw ingesteld. Log opnieuw in.",

            // ==================== Problem Messages ====================
            ["LearningStageRequired"] = "Kies je onderwijsniveau om je leertraject te bekijken.",
            ["ProblemNotFound"] = "Opgave niet gevonden.",
            ["DuplicateProblemQuestion"] = "Er bestaat al een identieke vraag in dit onderwijsniveau. Voeg een andere oefenopgave toe.",
            ["ProblemCreated"] = "Opgave succesvol toegevoegd.",
            ["ProblemUpdated"] = "Opgave succesvol bijgewerkt.",
            ["ProblemDeleted"] = "Opgave succesvol verwijderd.",
            ["ProblemHasStudentAttempts"] = "Deze opgave heeft pogingen van leerlingen. Maak een nieuwe opgave om hun geschiedenis te behouden.",
            ["ProblemHasStudentHistory"] = "Een opgave die gekoppeld is aan antwoorden, voortgang of favorieten van leerlingen kan niet worden verwijderd.",
            ["OptionsCountError"] = "Je moet precies 4 opties invoeren.",
            ["CorrectOptionError"] = "Er moet precies één juist antwoord zijn.",
            ["AnswerCorrect"] = "Goed gedaan! Je antwoord is juist.",
            ["AnswerWrong"] = "Je antwoord is onjuist. Probeer het opnieuw.",
            ["CategoryLocked"] = "Deze categorie vereist Premium. De eerste twee categorieën van elk niveau zijn gratis.",
            ["DailyQuotaExceeded"] = "Je hebt vandaag 10 nieuwe opgaven in dit niveau gebruikt. Je kunt eerdere opgaven opnieuw oefenen, wachten tot middernacht UTC of upgraden naar Premium.",
            ["TrainingAnswerCorrect"] = "Juist! Je voortgang is opgeslagen.",
            ["TrainingAnswerWrong"] = "Onjuist. Probeer het opnieuw.",
            ["AttemptHistoryRetrieved"] = "Pogingengeschiedenis succesvol opgehaald.",
            ["ErrorNotebookRetrieved"] = "Foutenschrift succesvol opgehaald.",
            ["ProblemArchivedFromErrorNotebook"] = "Opgave gearchiveerd uit het foutenschrift.",
            ["ProblemRestoredToErrorNotebook"] = "Opgave hersteld in het foutenschrift.",
            ["ProblemNotInErrorNotebook"] = "De opgave staat niet in het foutenschrift.",
            ["AlreadySolved"] = "Je hebt deze opgave al opgelost.",
            ["OnlyOneAttemptAllowed"] = "Je hebt je poging gebruikt. Er is slechts één poging per opgave toegestaan.",
            ["ProblemAlreadyAttempted"] = "Er is al een antwoord ingediend voor deze opgave.",
            ["RequiresLogin"] = "Log in of maak een gratis account aan om deze opgave op te lossen.",
            ["OptionNotFound"] = "De geselecteerde optie is niet gevonden.",

            // ==================== Category Messages ====================
            ["CategoryNotFound"] = "Categorie niet gevonden.",
            ["CategoryCreated"] = "Categorie succesvol aangemaakt.",
            ["CategoryUpdated"] = "Categorie succesvol bijgewerkt.",
            ["CategoryDeleted"] = "Categorie succesvol verwijderd.",
            ["CategoryHasProblems"] = "De categorie kan niet worden verwijderd omdat er gekoppelde opgaven zijn.",

            // ==================== Educational Stage Messages ====================
            ["InvalidAnalyticsWindow"] = "Ongeldige analyseperiode. Kies tussen 1 en 365 dagen.",
            ["StageNotFound"] = "Onderwijsniveau niet gevonden.",
            ["StageCreated"] = "Onderwijsniveau succesvol aangemaakt.",
            ["StageUpdated"] = "Onderwijsniveau succesvol bijgewerkt.",
            ["StageDeleted"] = "Onderwijsniveau succesvol verwijderd.",
            ["StageHasProblems"] = "Het onderwijsniveau kan niet worden verwijderd omdat er gekoppelde categorieën of opgaven zijn.",

            // ==================== User Messages ====================
            ["PremiumRequiredForSolution"] = "De oplossing bekijken vóór het antwoorden vereist Premium.",
            ["InvalidSubscriptionType"] = "Het abonnementstype moet Free of Premium zijn.",
            ["InvalidLearnerFilters"] = "Ongeldige zoekopdracht, filters of paginering voor leerlingen.",
            ["UserNotFound"] = "Gebruiker niet gevonden.",
            ["UserUpdated"] = "Gebruiker succesvol bijgewerkt.",
            ["UserDeleted"] = "Gebruiker succesvol verwijderd.",
            ["UserActivated"] = "Gebruiker succesvol geactiveerd.",
            ["UserDeactivated"] = "Gebruiker succesvol gedeactiveerd.",
            ["CannotDeleteAdmin"] = "De hoofdbeheerder kan niet worden verwijderd.",

            // ==================== Favorite Messages ====================
            ["AddedToFavorites"] = "Toegevoegd aan favorieten.",
            ["RemovedFromFavorites"] = "Verwijderd uit favorieten.",

            // ==================== Search Messages ====================
            ["SearchQueryEmpty"] = "Voer een zoekterm in.",
            ["NoResultsFound"] = "Geen resultaten gevonden voor je zoekopdracht.",

            // ==================== General Messages ====================
            ["Success"] = "Gelukt",
            ["UnexpectedError"] = "Er is een onverwachte fout opgetreden.",
            ["ServerError"] = "Interne serverfout.",
            ["BadRequest"] = "Ongeldig verzoek.",
            ["NotFound"] = "Bron niet gevonden.",
            ["ValidationError"] = "Validatiefout.",
            ["Conflict"] = "Er is een conflict opgetreden bij het opslaan van de gegevens.",
            ["RateLimitExceeded"] = "Te veel verzoeken. Probeer het later opnieuw.",
            ["InvalidImage"] = "Het afbeeldingsbestand is ongeldig."
        };

        internal static IReadOnlyCollection<string> MessageKeys => Messages.Keys;
        internal static IReadOnlyDictionary<string, string> DutchMessageCatalog => DutchMessages;

        /// <summary>
        /// Retrieves a localized message by key.
        /// </summary>
        public static string GetMessage(
            string key,
            string language = "ar",
            params object[] args)
        {
            if (!Messages.TryGetValue(
                    key,
                    out var message))
            {
                return key;
            }

            var text = NormalizeMessageLanguage(language) switch
            {
                "nl" => DutchMessages.TryGetValue(key, out var dutch)
                    ? dutch
                    : message.En,
                "en" => message.En,
                _ => message.Ar
            };

            return args.Length > 0
                ? string.Format(
                    CultureInfo.InvariantCulture,
                    text,
                    args)
                : text;
        }

        /// <summary>
        /// Creates a standardized successful response.
        /// </summary>
        public static ApiResponse<T> SuccessResponse<T>(
            T? data,
            string messageKey,
            string language = "ar",
            int statusCode = 200,
            MetaData? meta = null,
            params object[] args)
        {
            var message =
                GetMessage(
                    messageKey,
                    language,
                    args);

            return new ApiResponse<T>(
                data,
                message,
                statusCode,
                meta);
        }

        /// <summary>
        /// Creates a standardized error response.
        /// </summary>
        public static ApiResponse<T> ErrorResponse<T>(
            string messageKey,
            string language = "ar",
            int statusCode = 400,
            Dictionary<string, List<string>>? errors = null,
            params object[] args)
        {
            var message =
                GetMessage(
                    messageKey,
                    language,
                    args);

            return new ApiResponse<T>(
                message,
                statusCode,
                errors);
        }

        /// <summary>
        /// Extracts the requested language from middleware or HTTP headers.
        /// Always returns the legacy API language contract: "ar" or "en".
        /// </summary>
        public static string GetLanguageFromRequest(
            HttpRequest request)
        {
            var middlewareLanguage =
                request.HttpContext.Items["Language"]?
                    .ToString();

            if (middlewareLanguage is "ar" or "en")
            {
                return middlewareLanguage;
            }

            return IsEnglishTag(GetRequestedLanguageTag(request))
                ? "en"
                : "ar";
        }

        /// <summary>
        /// Extracts the primary requested language tag from X-Language (preferred) or Accept-Language.
        /// </summary>
        internal static string? GetRequestedLanguageTag(HttpRequest request)
        {
            var customLanguage = request.Headers["X-Language"]
                .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));

            if (!string.IsNullOrWhiteSpace(customLanguage))
            {
                return SelectPreferredLanguageTag(customLanguage);
            }

            var acceptValues = request.Headers["Accept-Language"];
            if (acceptValues.Count == 0)
            {
                return null;
            }

            var acceptLanguage = string.Join(",", acceptValues
                .Where(value => !string.IsNullOrWhiteSpace(value)));

            return string.IsNullOrWhiteSpace(acceptLanguage)
                ? null
                : SelectPreferredLanguageTag(acceptLanguage);
        }

        internal static bool IsEnglishTag(string? tag) =>
            !string.IsNullOrWhiteSpace(tag) &&
            (string.Equals(tag, "en", StringComparison.OrdinalIgnoreCase) ||
             tag.StartsWith("en-", StringComparison.OrdinalIgnoreCase) ||
             tag.StartsWith("en_", StringComparison.OrdinalIgnoreCase));

        internal static bool IsDutchTag(string? tag) =>
            !string.IsNullOrWhiteSpace(tag) &&
            (string.Equals(tag, "nl", StringComparison.OrdinalIgnoreCase) ||
             string.Equals(tag, "nl-NL", StringComparison.OrdinalIgnoreCase));

        private static string NormalizeMessageLanguage(string? language)
        {
            var tag = SelectPreferredLanguageTag(language);
            if (IsDutchTag(tag))
            {
                return "nl";
            }

            return IsEnglishTag(tag) ? "en" : "ar";
        }

        private static string? SelectPreferredLanguageTag(string? headerValue)
        {
            if (string.IsNullOrWhiteSpace(headerValue))
            {
                return null;
            }

            string? bestTag = null;
            double bestQuality = 0;

            foreach (var rawEntry in headerValue.Split(
                         ',',
                         StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var segments = rawEntry.Split(
                    ';',
                    StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

                if (segments.Length == 0 || string.IsNullOrWhiteSpace(segments[0]))
                {
                    continue;
                }

                var tag = segments[0];
                var quality = ParseQuality(segments);
                if (quality <= 0)
                {
                    continue;
                }

                if (quality > bestQuality)
                {
                    bestQuality = quality;
                    bestTag = tag;
                }
            }

            return bestTag;
        }

        private static double ParseQuality(string[] segments)
        {
            for (var i = 1; i < segments.Length; i++)
            {
                var segment = segments[i];
                if (!segment.StartsWith("q=", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var value = segment[2..].Trim();
                if (double.TryParse(
                        value,
                        NumberStyles.AllowDecimalPoint,
                        CultureInfo.InvariantCulture,
                        out var quality) &&
                    quality is >= 0 and <= 1)
                {
                    return quality;
                }

                return 0;
            }

            return 1.0;
        }
    }
}