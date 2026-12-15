namespace CatholicConnect.Seminary.Application.Constants
{
    /// <summary>
    /// Seminary-specific status codes returned in ResultArgs.StatusCode, in addition to the shared ErrorCodes.
    /// </summary>
    public static class SeminaryErrorCodes
    {
    }

    /// <summary>
    /// Seminary-specific user-facing messages returned in ResultArgs.StatusMessage, in addition to the shared ErrorMessages (Title Case, ending with a period).
    /// </summary>
    public static class SeminaryMessages
    {
        /// <summary>The sign-in answer when the e-mail is unknown or the password is wrong (the two are not told apart).</summary>
        public const string SignInFailed = "Email Or Password Is Incorrect.";

        /// <summary>The sign-in answer for a correct password of an inactive account.</summary>
        public const string AccountDisabled = "Your Account Is Disabled. Please Contact Your Seminary.";

        /// <summary>The sign-in answer for a correct password of a locked account.</summary>
        public const string AccountLocked = "Your Account Is Locked. Please Contact Your Seminary.";

        /// <summary>The sign-in answer for a correct password of an account that is linked to no seminary.</summary>
        public const string NoSeminaryAccess = "You Are Not Linked To Any Seminary.";

        /// <summary>The answer when a person asks to enter a seminary they are not linked to.</summary>
        public const string NotLinkedToSeminary = "You Are Not Linked To This Seminary.";

        /// <summary>The answer of a successful sign-in.</summary>
        public const string SignedIn = "Signed In Successfully.";

        /// <summary>The answer of a successful seminary choice or switch.</summary>
        public const string SeminaryChanged = "Seminary Changed Successfully.";

        /// <summary>The answer when a page is used before a seminary was chosen.</summary>
        public const string ChooseSeminaryFirst = "Please Choose A Seminary First.";

        /// <summary>The answer when the membership in the token no longer matches the database (role, seminary or dates changed).</summary>
        public const string SessionOutdated = "Your Access Has Changed. Please Sign In Again.";

        /// <summary>The answer when an action of the Administration group is asked by a person without it.</summary>
        public const string AdministrationGroupRequired = "This Action Needs The Administration Permission Group.";

        /// <summary>The answer when an action of the Formation Decisions group is asked by a person without it.</summary>
        public const string FormationDecisionsGroupRequired = "This Action Needs The Formation Decisions Permission Group.";

        /// <summary>The host start-up error when JWTSetting:Audience is missing or is not a Seminary Portal audience.</summary>
        public const string JwtAudienceMissing = "JWTSetting:Audience Must Be Set And End With \".Seminary\" For The Seminary API.";

        /// <summary>Validation: the e-mail of the sign-in form is empty.</summary>
        public const string EmailRequired = "Email Is Required.";

        /// <summary>Validation: the e-mail of the sign-in form is not an e-mail address.</summary>
        public const string EmailInvalid = "Email Is Not Valid.";

        /// <summary>Validation: the e-mail is longer than Seminary.UserAccount.Email (255 characters).</summary>
        public const string EmailTooLong = "Email Must Be At Most 255 Characters.";

        /// <summary>Validation: the password of the sign-in form is empty.</summary>
        public const string PasswordRequired = "Password Is Required.";

        /// <summary>Validation: the password is longer than the procedure parameter (40 characters).</summary>
        public const string PasswordTooLong = "Password Must Be At Most 40 Characters.";

        /// <summary>Validation: no seminary was named in a seminary choice.</summary>
        public const string SeminaryRequired = "Seminary Is Required.";

        /// <summary>The name is used by another active seminary.</summary>
        public const string SeminaryNameExists = "A Seminary With This Name Already Exists.";

        /// <summary>The stages do not fit the seminary type.</summary>
        public const string StagesInvalid = "A Minor Seminary Offers Only The Minor Seminary Pathway; Any Other Seminary Offers One Or More Of The Four Formation Stages.";

        /// <summary>A Religious Seminary is owned only by a Congregation (profile procedure result -7).</summary>
        public const string SeminaryReligiousOwner = "A Religious Seminary Must Be Owned By A Congregation.";

        /// <summary>The person is already staff of the seminary.</summary>
        public const string StaffExists = "This Person Is Already A Staff Member Of This Seminary.";

        /// <summary>A person without a Seminary Portal account needs a first password.</summary>
        public const string StaffPasswordRequired = "Enter A Password: This Person Has No Seminary Portal Account Yet.";

        /// <summary>The caller tried to remove their own Administration group.</summary>
        public const string StaffOwnGroup = "You Cannot Remove Your Own Administration Group.";

        /// <summary>The Administrator keeps Admin with both groups and cannot be ended.</summary>
        public const string StaffAdministratorProtected = "The Administrator Always Keeps Full Permissions And Access.";

        /// <summary>The caller tried to end their own access.</summary>
        public const string StaffOwnAccess = "You Cannot End Your Own Access.";

        /// <summary>Edit Staff: the Administrator and the caller's own account cannot be locked or made inactive.</summary>
        public const string StaffAccountProtected = "The Administrator And Your Own Account Cannot Be Locked Or Made Inactive.";

        /// <summary>Edit Staff: the new sign-in e-mail already belongs to another account.</summary>
        public const string StaffEmailUsed = "This Email Is Already Used By Another Account.";

        /// <summary>Staff photo: no file was sent.</summary>
        public const string PhotoRequired = "Select A Photo To Upload.";

        /// <summary>Staff photo: the file is not a PNG or JPEG image (checked by its first bytes).</summary>
        public const string PhotoTypeInvalid = "Upload A JPG Or PNG Photo.";

        /// <summary>Staff photo: the file is larger than 1 MB.</summary>
        public const string PhotoTooLarge = "The Photo Must Be At Most 1 MB.";

        /// <summary>Validation: the date of birth is in the future.</summary>
        public const string DateOfBirthInFuture = "Date Of Birth Cannot Be In The Future.";

        /// <summary>Validation: the gender is not one of the list.</summary>
        public const string GenderInvalid = "Choose A Valid Gender.";

        /// <summary>The access of a staff member was ended.</summary>
        public const string AccessEnded = "Access Ended Successfully.";

        /// <summary>The value already exists in its list.</summary>
        public const string ValueExists = "This Value Already Exists In The List.";

        /// <summary>The value is in use and was kept.</summary>
        public const string ValueInUse = "This Value Is In Use And Cannot Be Deleted. Deactivate It Instead.";

        /// <summary>The year level is already first or last.</summary>
        public const string CannotMove = "This Year Level Cannot Move Further.";

        /// <summary>Validation: a required name is empty.</summary>
        public const string NameRequired = "Name Is Required.";

        /// <summary>Validation: a text is longer than its column.</summary>
        public const string FieldTooLong = "A Field Is Longer Than Allowed.";

        /// <summary>Validation: no valid seminary type.</summary>
        public const string SeminaryTypeRequired = "Seminary Type Is Required.";

        /// <summary>Validation: no stage offered.</summary>
        public const string StagesRequired = "Select At Least One Formation Stage.";

        /// <summary>Validation: the city is empty.</summary>
        public const string CityRequired = "City Is Required.";

        /// <summary>Validation: no country.</summary>
        public const string CountryRequired = "Country Is Required.";

        /// <summary>Validation: an applicant who is not a United States citizen without a country of origin (script 866).</summary>
        public const string OriginCountryRequired = "Country Of Origin Is Required.";

        /// <summary>Validation: Edit Application without the application.</summary>
        public const string ApplicationRequired = "Application Is Required.";

        /// <summary>Validation: no state.</summary>
        public const string StateRequired = "State Is Required.";

        /// <summary>Validation: the zip code is empty.</summary>
        public const string ZipCodeRequired = "Zip Code Is Required.";

        /// <summary>Add Application: the state is not a state of the chosen country.</summary>
        public const string StateNotInCountry = "The State Does Not Belong To The Selected Country.";

        /// <summary>Validation: the establishment date is in the future.</summary>
        public const string EstablishedInFuture = "Established On Cannot Be In The Future.";

        /// <summary>Validation: the phone is not a phone number.</summary>
        public const string PhoneInvalid = "Enter A Valid Phone Number.";

        /// <summary>Seminary Profile: the phone has fewer than 10 digits or a character that is not a digit, space, +, -, ., ( or ).</summary>
        public const string ProfilePhoneInvalid = "Enter A Valid Phone Number With At Least 10 Digits.";

        /// <summary>Seminary Profile: the fax has fewer than 10 digits or a character that is not a digit, space, +, -, ., ( or ).</summary>
        public const string ProfileFaxInvalid = "Enter A Valid Fax Number With At Least 10 Digits.";

        /// <summary>Seminary Profile: the zip code of a United States address is not 5 digits or ZIP+4.</summary>
        public const string ZipInvalidUnitedStates = "Zip Code Must Be 5 Digits Or In The Format Of ZIP+4.";

        /// <summary>Seminary Profile: the seminary e-mail is too long or not an e-mail address.</summary>
        public const string ProfileEmailInvalid = "Enter A Valid Email Address.";

        /// <summary>Validation: the website does not start with http or https.</summary>
        public const string WebsiteInvalid = "Enter A Valid Website Address Starting With Http Or Https.";

        /// <summary>Validation: the start month is not 1 to 12.</summary>
        public const string StartMonthInvalid = "Academic Year Start Month Must Be 1 To 12.";

        /// <summary>Validation: the academic year is not like 2026-2027.</summary>
        public const string AcademicYearInvalid = "Enter The Current Academic Year Like 2026-2027.";

        /// <summary>Validation: the first name is empty.</summary>
        public const string FirstNameRequired = "First Name Is Required.";

        /// <summary>Validation: the last name is empty.</summary>
        public const string LastNameRequired = "Last Name Is Required.";

        /// <summary>Validation: no role was chosen.</summary>
        public const string RoleRequired = "Select At Least One Role.";

        /// <summary>Validation: a permission group was given to a person who is not Admin.</summary>
        public const string GroupsAdminOnly = "Permission Groups Are Given To Admins Only.";

        /// <summary>Validation: the end date is before the start date.</summary>
        public const string EndBeforeStart = "End Date Cannot Be Before Start Date.";

        /// <summary>Validation: the password does not follow the rule.</summary>
        public const string PasswordInvalid = "Password Must Be 8 To 40 Characters With An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.";

        /// <summary>Validation: no record was named.</summary>
        public const string RecordRequired = "The Record Is Required.";

        /// <summary>Validation: a menu of User Rights is not a staff menu.</summary>
        public const string RightsInvalid = "User Rights Contain A Menu That Cannot Be Ticked.";

        /// <summary>Validation: the stage is not 1 to 5.</summary>
        public const string StageInvalid = "Select A Valid Stage.";

        /// <summary>Validation: the step is not -1 or 1.</summary>
        public const string StepInvalid = "A Year Level Moves One Place Up Or Down.";

        /// <summary>Validation: the grade is empty.</summary>
        public const string GradeRequired = "Grade Is Required.";

        /// <summary>Validation: the master list is not 1 to 6.</summary>
        public const string MasterTypeInvalid = "Select A Valid List.";

        /// <summary>Validation: the credit category is not 1 or 2, or is set outside the course areas.</summary>
        public const string CreditCategoryInvalid = "Credit Category Is Philosophy Or Undergraduate Theology, For Course Areas Only.";

        /// <summary>Validation: a change type of a reason is not 1 to 5.</summary>
        public const string AppliesToInvalid = "Select Valid Status Changes.";

        /// <summary>Validation: a prerequisite minimum is out of range.</summary>
        public const string CreditMinimumInvalid = "Credit Hours Must Be Between 0 And 200.";

        /// <summary>Validation: the retention is out of range.</summary>
        public const string RetentionInvalid = "Retention Must Be Between 1 And 50 Years.";

        /// <summary>The paper or document needs the Confidential Documents right (the refusal is audited).</summary>
        public const string ConfidentialRightRequired = "This Paper Needs The Confidential Documents Right.";

        /// <summary>The application was already accepted or returned.</summary>
        public const string ApplicationClosed = "This Application Is Already Accepted Or Returned.";

        /// <summary>Accept was asked for an application that is not Ready.</summary>
        public const string ApplicationNotReady = "Only A Ready Application Can Be Accepted. Receive Or Waive Every Required Item First.";

        /// <summary>An application was accepted.</summary>
        public const string ApplicationAccepted = "Application Accepted Successfully.";

        /// <summary>An application was returned to the sponsor.</summary>
        public const string ApplicationReturned = "Application Returned Successfully.";

        /// <summary>Validation and upload: no file was sent.</summary>
        public const string FileRequired = "Select A File To Upload.";

        /// <summary>Validation and upload: the file is not a PDF, JPG, PNG or WebP (checked from its first bytes).</summary>
        public const string FileTypeInvalid = "Upload A PDF, JPG, PNG Or WebP File.";

        /// <summary>Validation: the file is larger than allowed.</summary>
        public const string FileTooLarge = "The File Must Be At Most 10 MB.";

        /// <summary>Validation: the date of birth is empty or in the future.</summary>
        public const string DateOfBirthRequired = "Date Of Birth Is Required.";

        /// <summary>Validation: the applicant is younger than 12.</summary>
        public const string ApplicantTooYoung = "The Applicant Must Be At Least 12 Years Old.";

        /// <summary>Validation: the sponsor type or the sponsor is missing.</summary>
        public const string SponsorRequired = "Sponsor Is Required.";

        /// <summary>Validation: the path is not 1 to 3.</summary>
        public const string PathRequired = "Path Is Required.";

        /// <summary>Validation: the intended academic year is not like 2027-2028.</summary>
        public const string StartYearInvalid = "Enter The Start Year Like 2027-2028.";

        /// <summary>Validation: a later starting stage has no reason.</summary>
        public const string StartStageReasonRequired = "A Reason Is Required To Start After The First Stage.";

        /// <summary>Validation: an applicant under 18 has no parent or guardian with an e-mail or a phone.</summary>
        public const string GuardianRequired = "A Parent Or Guardian With An Email Or Phone Is Required For An Applicant Under 18.";

        /// <summary>Validation: an education row has no school or there are too many rows.</summary>
        public const string EducationInvalid = "Each Education Row Needs A School, And At Most 10 Rows Are Allowed.";

        /// <summary>Validation: a checklist status is not 1 to 3.</summary>
        public const string ChecklistStatusInvalid = "Select Missing, Received Or Waived.";

        /// <summary>Validation: a waiver has no note.</summary>
        public const string WaiverNoteRequired = "A Waived Item Needs A Note.";

        /// <summary>Validation: the status filter is not 1 to 5.</summary>
        public const string StatusInvalid = "Select A Valid Status.";

        /// <summary>Validation: the start date is empty.</summary>
        public const string StartDateRequired = "Start Date Is Required.";

        /// <summary>Validation: a reason is empty.</summary>
        public const string ReasonRequired = "Reason Is Required.";

        /// <summary>The profile of a seminarian outside the caller's seminarians was asked for (the refusal is audited).</summary>
        public const string SeminarianNotYours = "Access Denied. This Seminarian Is Not One Of Yours.";

        /// <summary>A change of status was recorded and the sponsor notified.</summary>
        public const string StatusChanged = "Status Changed Successfully. Sponsor Notified.";

        /// <summary>The change is not possible for the current status or stage.</summary>
        public const string StatusChangeNotPossible = "This Change Is Not Possible For The Seminarian's Current Status.";

        /// <summary>The date is before the start of the leave or stage.</summary>
        public const string StatusDateInvalid = "The Date Cannot Be Before The Start Of The Current Stage Or Leave, And A Leave Needs A Later Expected Return.";

        /// <summary>The reason is not offered for this change.</summary>
        public const string StatusReasonInvalid = "Select A Reason Offered For This Change.";

        /// <summary>Validation: the change is not 1 to 6.</summary>
        public const string ChangeTypeInvalid = "Select A Valid Change.";

        /// <summary>Validation: the effective date is empty.</summary>
        public const string EffectiveDateRequired = "Effective Date Is Required.";

        /// <summary>Validation: a leave has no expected return.</summary>
        public const string ExpectedReturnRequired = "Expected Return Is Required For A Leave Of Absence.";

        /// <summary>Validation: a leave, withdrawal or dismissal has no reason.</summary>
        public const string StatusReasonRequired = "Reason Category Is Required.";

        /// <summary>Validation: the summary is empty.</summary>
        public const string SummaryRequired = "Summary Is Required.";

        /// <summary>Validation: a transition names no destination or new path.</summary>
        public const string TransitionDestinationRequired = "Select The Receiving Seminary And The New Path.";

        /// <summary>Validation: a transition that does not continue has no reason.</summary>
        public const string NotContinuedReasonRequired = "Enter Why The Seminarian Does Not Continue.";

        /// <summary>Formation: a proposal was recorded and sent to the deciding Admins.</summary>
        public const string ProposalSent = "Proposal Sent For Approval.";

        /// <summary>Formation: a proposal was approved.</summary>
        public const string ProposalApproved = "Approved. The Sponsor Can Now See The New Stage.";

        /// <summary>Formation: a proposal was rejected.</summary>
        public const string ProposalRejected = "Proposal Rejected.";

        /// <summary>Formation: a Formator was assigned.</summary>
        public const string FormatorAssigned = "Formator Assigned.";

        /// <summary>Formation: an out-of-order stage change was recorded.</summary>
        public const string StageChanged = "Saved. The Sponsor Can Now See The New Stage.";

        /// <summary>Formation: the sponsor's decision on a leave was recorded.</summary>
        public const string LeaveDecisionSaved = "Sponsor Decision Recorded.";

        /// <summary>Formation: the caller is not his Formator or an Admin.</summary>
        public const string ProposeNotYours = "Only His Formator Or An Admin Proposes.";

        /// <summary>Formation: the seminarian is on leave.</summary>
        public const string ProposeOnLeave = "He Is On Leave.";

        /// <summary>Formation: Vocational Synthesis has no next stage.</summary>
        public const string ProposeLastStage = "Priestly Ordination Closes This Stage (Milestones).";

        /// <summary>Formation: the Minor Seminary Pathway has no next stage.</summary>
        public const string ProposeMinorPathway = "The Minor Seminary Pathway Ends With A Transition.";

        /// <summary>Formation: a proposal is pending.</summary>
        public const string ProposePending = "A Proposal Is Already Pending.";

        /// <summary>Formation: no released evaluation recommends Advance.</summary>
        public const string ProposeNeedsEvaluation = "Needs A Released Evaluation Recommending Advance.";

        /// <summary>Formation: the move is not possible now.</summary>
        public const string MoveNotPossible = "This Stage Change Is Not Possible Now.";

        /// <summary>Formation: a check of the move is not met.</summary>
        public const string CheckNotMet = "A Required Check Is Not Met.";

        /// <summary>Formation: a year level is not of the stage.</summary>
        public const string YearLevelNotOfStage = "The Year Level Does Not Belong To The Stage.";

        /// <summary>Formation: the staff member is not an active Formator.</summary>
        public const string FormatorRequired = "Choose A Staff Member With The Formator Role.";

        /// <summary>Formation: the action is for an Admin.</summary>
        public const string AdminRequired = "Only An Admin Can Do This.";

        /// <summary>Formation: the Formator and the spiritual director would be the same person.</summary>
        public const string DirectorConflict = "The Formator And The Spiritual Director Must Be Different People.";

        /// <summary>Formation: the date is before the current stage, assignment or leave starts.</summary>
        public const string FormationDateInvalid = "The Date Is Before The Current Period Starts.";

        /// <summary>Check label: a released evaluation recommends Advance.</summary>
        public const string CheckEvaluationLabel = "Released Evaluation Recommends Advance";

        /// <summary>Check label: the philosophy credit hours.</summary>
        public const string CheckPhilosophyLabel = "Philosophy Credit Hours";

        /// <summary>Check label: the undergraduate theology credit hours.</summary>
        public const string CheckTheologyLabel = "Undergraduate Theology Credit Hours";

        /// <summary>Check label: the Diaconate ordination.</summary>
        public const string CheckDiaconateLabel = "Diaconate Ordination Recorded";

        /// <summary>Validation: no seminarian is selected.</summary>
        public const string SeminariansRequired = "Select At Least One Seminarian.";

        /// <summary>Validation: too many seminarians in one save.</summary>
        public const string TooManySeminarians = "Select At Most 100 Seminarians At A Time.";

        /// <summary>Validation: no Formator is selected.</summary>
        public const string FormatorStaffRequired = "Formator Is Required.";

        /// <summary>Validation: neither a staff member nor a name is given for the director.</summary>
        public const string DirectorRequired = "Select A Staff Member Or Enter The Director's Name.";

        /// <summary>Validation: no year level change is given.</summary>
        public const string YearLevelChangesRequired = "Change At Least One Year Level.";

        /// <summary>Validation: a year level is missing.</summary>
        public const string YearLevelRequired = "Year Level Is Required.";

        /// <summary>Validation: who gave the sponsor's approval is missing.</summary>
        public const string SponsorApprovedByRequired = "Enter Who Gave The Sponsor's Approval.";

        /// <summary>Validation: the day of the sponsor's approval is missing or in the future.</summary>
        public const string SponsorApprovedOnInvalid = "Enter The Day Of The Sponsor's Approval (Not In The Future).";

        /// <summary>Evaluations: a cycle was opened (or extended).</summary>
        public const string CycleOpened = "Cycle Opened Successfully.";

        /// <summary>Evaluations: a correction was started.</summary>
        public const string CorrectionCreated = "Correction Created. The Sponsor Sees Both Versions.";

        /// <summary>Evaluations: the draft was submitted.</summary>
        public const string EvaluationSubmitted = "Submitted For Faculty Review.";

        /// <summary>Evaluations: the self-evaluation was waived.</summary>
        public const string SelfEvaluationWaived = "Self-Evaluation Waived.";

        /// <summary>Evaluations: a vote was recorded or replaced.</summary>
        public const string VoteRecorded = "Vote Recorded.";

        /// <summary>Evaluations: the faculty review was closed.</summary>
        public const string ReviewClosed = "Review Closed.";

        /// <summary>Evaluations: the evaluation was sent back.</summary>
        public const string EvaluationSentBack = "Sent Back To The Formator.";

        /// <summary>Evaluations: the Admin signed.</summary>
        public const string EvaluationSigned = "Signed Successfully.";

        /// <summary>Evaluations: the evaluation was released.</summary>
        public const string EvaluationReleased = "Released To The Sponsor.";

        /// <summary>Evaluations: the caller is the seminarian's spiritual director.</summary>
        public const string EvaluationExcluded = "Excluded: You Are Recorded As His Spiritual Director.";

        /// <summary>Evaluations: the step is not possible in the present state.</summary>
        public const string EvaluationWrongState = "This Step Is Not Possible At The Evaluation's Present Stage.";

        /// <summary>Evaluations: the self-evaluation is still pending.</summary>
        public const string SelfEvaluationPending = "Submit Opens When The Self-Evaluation Is Submitted Or Waived.";

        /// <summary>Evaluations: the draft's author cannot sign as Admin.</summary>
        public const string AuthorCannotSign = "You Wrote This Draft And Cannot Sign It As Admin.";

        /// <summary>Evaluations: the release is blocked.</summary>
        public const string ReleaseBlocked = "Release Is Blocked: The Seminarian's Reading And A Signed Consent Form Are Needed.";

        /// <summary>Evaluations: the caller may not write the draft.</summary>
        public const string NotDraftWriter = "You Cannot Edit This Draft.";

        /// <summary>Evaluations: no Active seminarian matches the new cycle.</summary>
        public const string NoSeminariansMatch = "No Active Seminarian Matches This Choice.";

        /// <summary>Evaluations: only Formators and Faculty vote.</summary>
        public const string NotAVoter = "Only Formators And Faculty Vote.";

        /// <summary>Evaluations: a template is not of the seminary or of the right kind.</summary>
        public const string TemplateInvalid = "Select A Valid Template.";

        /// <summary>Validation: the cycle name is missing.</summary>
        public const string CycleNameRequired = "Cycle Name Is Required.";

        /// <summary>Validation: the academic year is missing.</summary>
        public const string AcademicYearRequired = "Academic Year Is Required.";

        /// <summary>Validation: the cycle type is not 1 or 2.</summary>
        public const string CycleTypeInvalid = "Select A Valid Cycle Type.";

        /// <summary>Validation: the scope is not 1 to 4.</summary>
        public const string ScopeInvalid = "Select Who The Cycle Covers.";

        /// <summary>Validation: too many picked seminarians.</summary>
        public const string TooManyPicked = "Select At Most 500 Seminarians.";

        /// <summary>Validation: the due dates are out of order.</summary>
        public const string DueDatesOrder = "The Due Dates Must Follow The Order Of The Cycle.";

        /// <summary>Validation: a dimension is not 1 to 4, or repeated.</summary>
        public const string DimensionInvalid = "Select A Valid Dimension.";

        /// <summary>Validation: too many answers in one save.</summary>
        public const string TooManyAnswers = "A Draft Holds At Most 200 Answers.";

        /// <summary>Validation: the vote is not 1 to 4.</summary>
        public const string VoteInvalid = "Select A Valid Vote.";

        /// <summary>Validation: the recommendation is not 1 to 6.</summary>
        public const string RecommendationInvalid = "Select A Valid Recommendation.";

        /// <summary>Validation: Advance With Conditions has no conditions.</summary>
        public const string ConditionsRequired = "Enter The Conditions.";

        /// <summary>Validation: the note of a send back is missing.</summary>
        public const string NoteRequired = "Enter A Note For The Formator.";

        /// <summary>Academics: seminarians were enrolled.</summary>
        public const string Enrolled = "Enrolled Successfully.";

        /// <summary>Academics: the grades were handed in.</summary>
        public const string GradesSubmitted = "Grades Submitted Successfully.";

        /// <summary>Academics: a semester was locked.</summary>
        public const string SemesterLocked = "Semester Locked. Credits Are Totalled.";

        /// <summary>Academics: a transcript was released.</summary>
        public const string TranscriptReleased = "Transcript Released To The Sponsor.";

        /// <summary>Academics: the term is already set up in the academic year.</summary>
        public const string SemesterExists = "This Semester Is Already Set Up.";

        /// <summary>Academics: the course code is already in the semester.</summary>
        public const string CourseCodeExists = "This Course Code Is Already In The Semester.";

        /// <summary>Academics: the semester is locked.</summary>
        public const string SemesterIsLocked = "This Semester Is Locked; Grades And Courses Can No Longer Change.";

        /// <summary>Academics: grades are missing.</summary>
        public const string GradesMissing = "Enter A Grade For Every Seminarian, Or Mark The Missing Ones Incomplete.";

        /// <summary>Academics: a grade does not fit the course.</summary>
        public const string GradeInvalid = "A Grade Does Not Fit The Course's Grading.";

        /// <summary>Academics: the consent form is not signed.</summary>
        public const string TranscriptConsentRequired = "Release Is Blocked: The Consent Form Is Not Signed.";

        /// <summary>Academics: Faculty see and grade only their own courses.</summary>
        public const string NotYourCourse = "You Can Open Only Your Own Courses.";

        /// <summary>Academics: everyone chosen is already enrolled.</summary>
        public const string AlreadyEnrolled = "Everyone Chosen Is Already Enrolled.";

        /// <summary>Validation: the semester is missing.</summary>
        public const string SemesterRequired = "Semester Is Required.";

        /// <summary>Validation: the term is not 1 to 4.</summary>
        public const string TermInvalid = "Select A Valid Term.";

        /// <summary>Validation: the course code is missing.</summary>
        public const string CourseCodeRequired = "Course Code Is Required.";

        /// <summary>Validation: the course title is missing.</summary>
        public const string CourseTitleRequired = "Course Title Is Required.";

        /// <summary>Validation: the course area is missing.</summary>
        public const string AreaRequired = "Course Area Is Required.";

        /// <summary>Validation: the credit hours are out of range.</summary>
        public const string CreditHoursInvalid = "Credit Hours Must Be Between 0 And 99.9.";

        /// <summary>Validation: the grading mode is not 1 or 2.</summary>
        public const string GradingModeInvalid = "Select A Valid Grading Mode.";

        /// <summary>Validation: neither a year level nor a seminarian is chosen.</summary>
        public const string EnrollChoiceRequired = "Choose A Year Level Or At Least One Seminarian.";

        /// <summary>Validation: more than one grade is set for a seminarian, or a value is out of range.</summary>
        public const string GradeEntryInvalid = "Enter One Valid Grade Per Seminarian.";

        /// <summary>Validation: no grade row is sent.</summary>
        public const string GradesRequired = "Enter At Least One Grade.";

        /// <summary>Internships: a placement was proposed.</summary>
        public const string PlacementProposed = "Saved Successfully. Waiting For The Sponsor's Site Approval.";

        /// <summary>Internships: the sponsor's site approval was recorded.</summary>
        public const string SiteApprovalRecorded = "Site Approval Recorded.";

        /// <summary>Internships: a placement was started.</summary>
        public const string PlacementStarted = "Placement Started.";

        /// <summary>Internships: a week was confirmed.</summary>
        public const string WeekConfirmed = "Week Confirmed.";

        /// <summary>Internships: a supervisor evaluation was recorded.</summary>
        public const string SupervisorEvaluationRecorded = "Supervisor Evaluation Recorded.";

        /// <summary>Internships: the final evaluation was reviewed.</summary>
        public const string PlacementReviewed = "Marked As Reviewed.";

        /// <summary>Internships: a site of that name exists.</summary>
        public const string SiteNameExists = "A Site With This Name Already Exists.";

        /// <summary>Internships: the step is not possible at the placement's status.</summary>
        public const string PlacementWrongState = "This Step Is Not Possible At The Placement's Present Status.";

        /// <summary>Internships: no open evaluation to attach the final supervisor evaluation to.</summary>
        public const string NoOpenEvaluation = "There Is No Open Evaluation To Attach It To.";

        /// <summary>Internships: no supervisor on the form or on the site.</summary>
        public const string SupervisorRequired = "Enter The Supervisor, Or Choose External Evaluation.";

        /// <summary>Validation: the placement type is missing.</summary>
        public const string PlacementTypeRequired = "Placement Type Is Required.";

        /// <summary>Validation: the site is missing.</summary>
        public const string SiteRequired = "Site Is Required.";

        /// <summary>Validation: the evaluation method is not 1 to 3.</summary>
        public const string EvaluationMethodInvalid = "Select A Valid Evaluation Method.";

        /// <summary>Validation: the hours per week are out of range.</summary>
        public const string HoursPerWeekInvalid = "Hours Per Week Must Be Between 0 And 168.";

        /// <summary>Validation: the supervisor evaluation type is not 1 or 2.</summary>
        public const string SupervisorEvaluationTypeInvalid = "Select Mid-Point Or Final.";

        /// <summary>Validation: who filled in the evaluation is missing.</summary>
        public const string SubmittedByRequired = "Enter Who Filled In The Evaluation.";

        /// <summary>Validation: a rating has no skill.</summary>
        public const string SkillRequired = "Each Rating Needs A Skill.";

        /// <summary>Validation: too many ratings.</summary>
        public const string TooManyItems = "An Evaluation Holds At Most 50 Ratings.";

        /// <summary>Validation: the comment is missing.</summary>
        public const string CommentRequired = "Comment Is Required.";

        /// <summary>Milestones: the vote was opened.</summary>
        public const string VotingOpened = "Voting Opened.";

        /// <summary>Milestones: the petition was sent to the sponsor.</summary>
        public const string PetitionSent = "Sent To The Sponsor.";

        /// <summary>Milestones: the sponsor's decision was recorded.</summary>
        public const string DecisionRecorded = "Decision Recorded Successfully.";

        /// <summary>Milestones: the ceremony was recorded.</summary>
        public const string CeremonyRecorded = "Ceremony Recorded Successfully.";

        /// <summary>Milestones: a petition for the milestone is open or received.</summary>
        public const string PetitionExists = "A Petition For This Milestone Is Already Open Or Received.";

        /// <summary>Milestones: the spiritual director cannot vote.</summary>
        public const string VoteExcluded = "You Are Recorded As His Spiritual Director And Cannot Vote.";

        /// <summary>Milestones: the step is not possible at the petition's status.</summary>
        public const string PetitionWrongState = "This Step Is Not Possible At The Petition's Present Status.";

        /// <summary>Milestones: a canonical check fails.</summary>
        public const string ChecksFailed = "Cannot Send To The Sponsor While A Canonical Check Fails.";

        /// <summary>Milestones: a dimissorial letter is needed.</summary>
        public const string DimissorialRequired = "A Dimissorial Letter Is Required For This Ordination.";

        /// <summary>Milestones: the ordaining bishop is needed.</summary>
        public const string BishopRequired = "Enter The Ordaining Bishop.";

        /// <summary>Validation: the milestone is not 1 to 5.</summary>
        public const string MilestoneInvalid = "Select A Valid Milestone.";

        /// <summary>Validation: the petition date is missing.</summary>
        public const string PetitionDateRequired = "Petition Date Is Required.";

        /// <summary>Validation: the decision is not Called, Deferred or Not Called.</summary>
        public const string DecisionInvalid = "Select Called, Deferred Or Not Called.";

        /// <summary>Validation: who decided for the sponsor is missing.</summary>
        public const string AuthorityNameRequired = "Enter Who Decided For The Sponsor.";

        /// <summary>Validation: the office is not 1 or 2.</summary>
        public const string AuthorityOfficeInvalid = "Select A Valid Office.";

        /// <summary>Validation: the day of the decision is missing or in the future.</summary>
        public const string DecisionDateInvalid = "Enter The Day Of The Decision (Not In The Future).";

        /// <summary>Validation: the ceremony date is missing.</summary>
        public const string CeremonyDateRequired = "Ceremony Date Is Required.";

        /// <summary>Validation: the dimissorial letter is half filled in.</summary>
        public const string DimissorialIncomplete = "Enter Who Issued The Dimissorial Letter And Its Day.";

        /// <summary>Check label 1.</summary>
        public const string CheckAdmittedLabel = "Admitted To The Seminary";

        /// <summary>Check label 2.</summary>
        public const string CheckCandidacyLabel = "Candidacy Received";

        /// <summary>Check label 3.</summary>
        public const string CheckLectorLabel = "Lector Received";

        /// <summary>Check label 4.</summary>
        public const string CheckMinistriesLabel = "Lector And Acolyte Received";

        /// <summary>Check label 5.</summary>
        public const string CheckAcolyteIntervalLabel = "Six Months After Acolyte";

        /// <summary>Check label 6.</summary>
        public const string CheckAge23Label = "At Least 23 Years Old";

        /// <summary>Check label 7.</summary>
        public const string CheckVowsLabel = "Perpetual Vows Recorded";

        /// <summary>Check label 8.</summary>
        public const string CheckCelibacyLabel = "Promise Of Celibacy";

        /// <summary>Check label 9.</summary>
        public const string CheckAge25Label = "At Least 25 Years Old";

        /// <summary>Check label 10.</summary>
        public const string CheckDiaconateIntervalLabel = "Six Months After The Diaconate";

        /// <summary>Check label 11.</summary>
        public const string CheckLetterLabel = "Petition Letter";

        /// <summary>Check label 12.</summary>
        public const string CheckFreedomLabel = "Declaration Of Freedom";

        /// <summary>Check label 13.</summary>
        public const string CheckRetreatLabel = "Retreat Before Ordination";

        /// <summary>Check label 14.</summary>
        public const string CheckScrutinyLabel = "Scrutiny";

        /// <summary>Check label 15.</summary>
        public const string CheckCertificatesLabel = "Baptism And Confirmation Certificates";

        /// <summary>The role name of an Admin.</summary>
        public const string AdminRoleName = "Admin";

        /// <summary>The role name of a Formator.</summary>
        public const string FormatorRoleName = "Formator";

        /// <summary>The role name of a Faculty member.</summary>
        public const string FacultyRoleName = "Faculty";

        /// <summary>The role name of a seminarian.</summary>
        public const string SeminarianRoleName = "Seminarian";

        /// <summary>The name of the Administration permission group.</summary>
        public const string AdministrationGroupName = "Administration";

        /// <summary>The name of the Formation Decisions permission group.</summary>
        public const string FormationDecisionsGroupName = "Formation Decisions";
    }

    /// <summary>
    /// Log templates written by the Seminary service.
    /// </summary>
    public static class SeminaryLogMessages
    {
        /// <summary>A sign-in failed with an exception.</summary>
        public const string SignInFailed = "Seminary Portal sign-in failed.";

        /// <summary>Entering a seminary failed with an exception.</summary>
        public const string ChooseSeminaryFailed = "Entering seminary {SeminaryId} failed for user {UserId}.";

        /// <summary>Reading the session failed with an exception.</summary>
        public const string GetSessionFailed = "Reading the Seminary Portal session failed for user {UserId}.";

        /// <summary>The access check failed with an exception.</summary>
        public const string AccessCheckFailed = "The Seminary Portal access check failed for user {UserId}.";

        /// <summary>A person asked to enter a seminary they are not linked to.</summary>
        public const string SeminaryRefused = "User {UserId} is not linked to seminary {SeminaryId}.";

        /// <summary>The membership in the token no longer matches the database.</summary>
        public const string SessionOutdated = "The Seminary Portal token of user {UserId} no longer matches seminary {SeminaryId}.";

        /// <summary>A feature right refused an action.</summary>
        public const string FeatureDenied = "User {UserId} was refused feature {FeatureId} in seminary {SeminaryId} (write {RequiresWrite}).";

        /// <summary>A module 2 operation (Seminary Profile, Staff And Rights, Settings) failed with an exception.</summary>
        public const string SetupFailed = "{Operation} failed for user {UserId} in seminary {SeminaryId}.";

        /// <summary>A module 3 operation (Admissions) failed with an exception.</summary>
        public const string AdmissionsFailed = "Admissions {Operation} failed for user {UserId} in seminary {SeminaryId}.";

        /// <summary>A module 4 operation (Seminarians) failed with an exception.</summary>
        public const string SeminariansFailed = "Seminarians {Operation} failed for user {UserId} in seminary {SeminaryId}.";

        /// <summary>A module 5 operation (Formation) failed with an exception.</summary>
        public const string FormationFailed = "Formation {Operation} failed for user {UserId} in seminary {SeminaryId}.";

        /// <summary>A module 6 operation (Evaluations) failed with an exception.</summary>
        public const string EvaluationsFailed = "Evaluations {Operation} failed for user {UserId} in seminary {SeminaryId}.";

        /// <summary>A module 7 operation (Academics) failed with an exception.</summary>
        public const string AcademicsFailed = "Academics {Operation} failed for user {UserId} in seminary {SeminaryId}.";

        /// <summary>A module 8 operation (Internships) failed with an exception.</summary>
        public const string InternshipsFailed = "Internships {Operation} failed for user {UserId} in seminary {SeminaryId}.";

        /// <summary>A module 9 operation (Milestones) failed with an exception.</summary>
        public const string MilestonesFailed = "Milestones {Operation} failed for user {UserId} in seminary {SeminaryId}.";

        /// <summary>A module 1 operation (Dashboard) failed with an exception.</summary>
        public const string DashboardFailed = "Dashboard {Operation} failed for user {UserId} in seminary {SeminaryId}.";

        /// <summary>The stored file of a document is missing from the folder.</summary>
        public const string DocumentFileMissing = "The stored file {StoredFileName} of document {DocumentId} is missing.";

        /// <summary>A stored file could not be removed after a refused or failed save.</summary>
        public const string DocumentCleanupFailed = "The stored file {StoredFileName} could not be removed after a refused save.";

        /// <summary>The photo file of a staff member is missing from the file folder.</summary>
        public const string StaffPhotoFileMissing = "The stored photo {StoredFileName} of staff member {StaffId} is missing.";

        /// <summary>A permission group refused an action.</summary>
        public const string GroupDenied = "User {UserId} was refused the permission group {Group} in seminary {SeminaryId}.";
    }
}
