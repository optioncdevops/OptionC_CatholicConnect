-- =====================================================================================================================
-- Job Portal (CFRSaaSApps) script 010: the option lists, with the ids and names of the parish database so the API and the
-- screens keep their values: EducationLevel, EmploymentType, ExperienceLevel, LanguageLevel, WorkplaceType and the 150
-- skills of the starting list (JobPortal.Skill, identity: inserted with their ids).
-- Runs on: CFRSaaSApps. Depends on: 009. Phase: JP11 step C4. Insert-only MERGE (a row changed later is not overwritten).
-- =====================================================================================================================
SET NOCOUNT ON;

IF OBJECT_ID(N'JobPortal.Account', N'U') IS NULL OR OBJECT_ID(N'JobPortal.JobCategory', N'U') IS NULL
    THROW 50001, N'Run scripts 001 to 008 first.', 1;
GO

MERGE JobPortal.EducationLevel AS t
USING (VALUES
    (1, N'No Formal Requirement', 1),
    (2, N'High School', 2),
    (3, N'Diploma', 3),
    (4, N'Bachelor''s Degree', 4),
    (5, N'Master''s Degree', 5),
    (6, N'Doctorate', 6)
) AS s (Id, Name, SortOrder)
   ON t.Id = s.Id
WHEN NOT MATCHED BY TARGET THEN INSERT (Id, Name, SortOrder) VALUES (s.Id, s.Name, s.SortOrder);
GO

MERGE JobPortal.EmploymentType AS t
USING (VALUES
    (1, N'Full Time', 1),
    (2, N'Part Time', 2),
    (3, N'Contract', 3),
    (4, N'Temporary', 4),
    (5, N'Volunteer', 5),
    (6, N'Internship', 6)
) AS s (Id, Name, SortOrder)
   ON t.Id = s.Id
WHEN NOT MATCHED BY TARGET THEN INSERT (Id, Name, SortOrder) VALUES (s.Id, s.Name, s.SortOrder);
GO

MERGE JobPortal.ExperienceLevel AS t
USING (VALUES
    (1, N'Entry Level', 1),
    (2, N'Mid Level', 2),
    (3, N'Senior Level', 3),
    (4, N'Director', 4)
) AS s (Id, Name, SortOrder)
   ON t.Id = s.Id
WHEN NOT MATCHED BY TARGET THEN INSERT (Id, Name, SortOrder) VALUES (s.Id, s.Name, s.SortOrder);
GO

MERGE JobPortal.LanguageLevel AS t
USING (VALUES
    (1, N'Basic', 1),
    (2, N'Conversational', 2),
    (3, N'Fluent', 3),
    (4, N'Native', 4)
) AS s (Id, Name, SortOrder)
   ON t.Id = s.Id
WHEN NOT MATCHED BY TARGET THEN INSERT (Id, Name, SortOrder) VALUES (s.Id, s.Name, s.SortOrder);
GO

MERGE JobPortal.WorkplaceType AS t
USING (VALUES
    (1, N'On-site', 1),
    (2, N'Hybrid', 2),
    (3, N'Remote', 3)
) AS s (Id, Name, SortOrder)
   ON t.Id = s.Id
WHEN NOT MATCHED BY TARGET THEN INSERT (Id, Name, SortOrder) VALUES (s.Id, s.Name, s.SortOrder);
GO

SET IDENTITY_INSERT JobPortal.Skill ON;
MERGE JobPortal.Skill AS t
USING (VALUES
    (45, N'Accounting', 1),
    (46, N'Admissions', 1),
    (47, N'Advocacy', 1),
    (48, N'Art Instruction', 1),
    (49, N'Audio-Visual Technology', 1),
    (50, N'Bereavement Support', 1),
    (51, N'Board Relations', 1),
    (52, N'Bookkeeping', 1),
    (53, N'Budgeting', 1),
    (54, N'Campus Ministry', 1),
    (55, N'Canon Law', 1),
    (56, N'Carpentry', 1),
    (57, N'Case Management', 1),
    (58, N'Catechesis', 1),
    (59, N'Catering', 1),
    (60, N'Child Protection', 1),
    (61, N'Choir Direction', 1),
    (62, N'Classroom Management', 1),
    (63, N'Classroom Teaching', 1),
    (64, N'Cleaning', 1),
    (65, N'Community Outreach', 1),
    (66, N'Conflict Resolution', 1),
    (67, N'Contract Management', 1),
    (68, N'Cooking', 1),
    (69, N'Copywriting', 1),
    (70, N'Counseling', 1),
    (71, N'CPR', 1),
    (72, N'Crisis Intervention', 1),
    (73, N'Curriculum Development', 1),
    (74, N'Customer Service', 1),
    (75, N'Data Entry', 1),
    (76, N'Database Management', 1),
    (77, N'Disability Support', 1),
    (78, N'Donor Relations', 1),
    (79, N'Driving', 1),
    (80, N'Early Childhood Education', 1),
    (81, N'Editing', 1),
    (82, N'Educational Technology', 1),
    (83, N'Elder Care', 1),
    (84, N'Electrical Work', 1),
    (85, N'Evangelization', 1),
    (86, N'Event Planning', 1),
    (87, N'Facilities Management', 1),
    (88, N'Faith Formation', 1),
    (89, N'Family Ministry', 1),
    (90, N'Financial Reporting', 1),
    (91, N'First Aid', 1),
    (92, N'Food Bank Operations', 1),
    (93, N'Food Safety', 1),
    (94, N'Fundraising', 1),
    (95, N'Gardening', 1),
    (96, N'Grant Writing', 1),
    (97, N'Graphic Design', 1),
    (98, N'Groundskeeping', 1),
    (99, N'Health and Safety', 1),
    (100, N'Health Education', 1),
    (101, N'Home Care', 1),
    (102, N'Hospice Care', 1),
    (103, N'Hospital Chaplaincy', 1),
    (104, N'Housekeeping', 1),
    (105, N'Human Resources', 1),
    (106, N'Infection Control', 1),
    (107, N'Instrumental Music', 1),
    (108, N'Inventory Management', 1),
    (109, N'IT Support', 1),
    (110, N'Laboratory Work', 1),
    (111, N'Leadership', 1),
    (112, N'Legal Compliance', 1),
    (113, N'Lesson Planning', 1),
    (114, N'Library Management', 1),
    (115, N'Literacy Instruction', 1),
    (116, N'Liturgy Planning', 1),
    (117, N'Livestreaming', 1),
    (118, N'Maintenance', 1),
    (119, N'Marketing', 1),
    (120, N'Marriage Preparation', 1),
    (121, N'Mathematics Instruction', 1),
    (122, N'Media Relations', 1),
    (123, N'Mediation', 1),
    (124, N'Medical Records', 1),
    (125, N'Medication Administration', 1),
    (126, N'Mental Health Support', 1),
    (127, N'Mentoring', 1),
    (128, N'Music Ministry', 1),
    (129, N'Needs Assessment', 1),
    (130, N'Network Administration', 1),
    (131, N'Newsletter Production', 1),
    (132, N'Nursing', 1),
    (133, N'Nutrition', 1),
    (134, N'Office Administration', 1),
    (135, N'Organ', 1),
    (136, N'Painting', 1),
    (137, N'Parish Administration', 1),
    (138, N'Pastoral Care', 1),
    (139, N'Patient Care', 1),
    (140, N'Payroll', 1),
    (141, N'Pharmacy', 1),
    (142, N'Photography', 1),
    (143, N'Physical Education', 1),
    (144, N'Physiotherapy', 1),
    (145, N'Piano', 1),
    (146, N'Plumbing', 1),
    (147, N'Policy Writing', 1),
    (148, N'Prison Ministry', 1),
    (149, N'Problem Solving', 1),
    (150, N'Procurement', 1),
    (151, N'Program Evaluation', 1),
    (152, N'Project Management', 1),
    (153, N'Proofreading', 1),
    (154, N'Property Management', 1),
    (155, N'Public Relations', 1),
    (156, N'Public Speaking', 1),
    (157, N'Reception', 1),
    (158, N'Records Management', 1),
    (159, N'Recruitment', 1),
    (160, N'Refugee Support', 1),
    (161, N'Religious Education', 1),
    (162, N'Report Writing', 1),
    (163, N'Retreat Leadership', 1),
    (164, N'Risk Management', 1),
    (165, N'Sacramental Preparation', 1),
    (166, N'Sacristan Duties', 1),
    (167, N'Safeguarding', 1),
    (168, N'Scheduling', 1),
    (169, N'School Administration', 1),
    (170, N'Science Instruction', 1),
    (171, N'Scripture Study', 1),
    (172, N'Security', 1),
    (173, N'Shelter Operations', 1),
    (174, N'Social Media', 1),
    (175, N'Social Work', 1),
    (176, N'Special Education', 1),
    (177, N'Spiritual Direction', 1),
    (178, N'Spreadsheets', 1),
    (179, N'Strategic Planning', 1),
    (180, N'Student Assessment', 1),
    (181, N'Student Counseling', 1),
    (182, N'Teamwork', 1),
    (183, N'Theology', 1),
    (184, N'Time Management', 1),
    (185, N'Training Delivery', 1),
    (186, N'Translation', 1),
    (187, N'Tutoring', 1),
    (188, N'Video Production', 1),
    (189, N'Vocal Performance', 1),
    (190, N'Volunteer Coordination', 1),
    (191, N'Website Maintenance', 1),
    (192, N'Written Communication', 1),
    (193, N'Young Adult Ministry', 1),
    (194, N'Youth Ministry', 1)
) AS s (Id, Name, IsActive)
   ON t.Id = s.Id OR t.Name = s.Name
WHEN NOT MATCHED BY TARGET THEN INSERT (Id, Name, IsActive) VALUES (s.Id, s.Name, s.IsActive);
SET IDENTITY_INSERT JobPortal.Skill OFF;
GO

SELECT (SELECT COUNT(*) FROM JobPortal.EmploymentType) AS EmploymentTypes, (SELECT COUNT(*) FROM JobPortal.WorkplaceType) AS WorkplaceTypes,
       (SELECT COUNT(*) FROM JobPortal.Skill) AS Skills;
GO
