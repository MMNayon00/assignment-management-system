--
-- PostgreSQL database dump
--


-- Dumped from database version 16.14
-- Dumped by pg_dump version 16.14

SET statement_timeout = 0;
SET lock_timeout = 0;
SET idle_in_transaction_session_timeout = 0;
SET client_encoding = 'UTF8';
SET standard_conforming_strings = on;
SELECT pg_catalog.set_config('search_path', '', false);
SET check_function_bodies = false;
SET xmloption = content;
SET client_min_messages = warning;
SET row_security = off;

SET default_tablespace = '';

SET default_table_access_method = heap;

--
-- Name: __EFMigrationsHistory; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public."__EFMigrationsHistory" (
    "MigrationId" character varying(150) NOT NULL,
    "ProductVersion" character varying(32) NOT NULL
);


--
-- Name: app_settings; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.app_settings (
    "Id" uuid NOT NULL,
    "Key" character varying(100) NOT NULL,
    "Value" character varying(500) NOT NULL,
    "UpdatedAt" timestamp with time zone NOT NULL
);


--
-- Name: assignments; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.assignments (
    "Id" uuid NOT NULL,
    "Title" character varying(160) NOT NULL,
    "Description" text NOT NULL,
    "Deadline" timestamp with time zone NOT NULL,
    "MaxMarks" integer NOT NULL,
    "Status" integer NOT NULL,
    "ClassId" uuid NOT NULL,
    "SubjectId" uuid NOT NULL,
    "CreatedByTeacherId" uuid NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    "UpdatedAt" timestamp with time zone NOT NULL
);


--
-- Name: classes; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.classes (
    "Id" uuid NOT NULL,
    "Name" character varying(100) NOT NULL,
    "Code" character varying(20) NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    "UpdatedAt" timestamp with time zone NOT NULL
);


--
-- Name: subjects; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.subjects (
    "Id" uuid NOT NULL,
    "Name" character varying(100) NOT NULL,
    "Code" character varying(20) NOT NULL,
    "ClassId" uuid NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    "UpdatedAt" timestamp with time zone NOT NULL
);


--
-- Name: submissions; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.submissions (
    "Id" uuid NOT NULL,
    "AssignmentId" uuid NOT NULL,
    "StudentId" uuid NOT NULL,
    "AnswerText" text NOT NULL,
    "FileUrl" character varying(500),
    "SubmittedAt" timestamp with time zone NOT NULL,
    "IsLate" boolean NOT NULL,
    "Status" integer NOT NULL,
    "Marks" integer,
    "Feedback" character varying(2000),
    "CreatedAt" timestamp with time zone NOT NULL,
    "UpdatedAt" timestamp with time zone NOT NULL
);


--
-- Name: teacher_assignments; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.teacher_assignments (
    "Id" uuid NOT NULL,
    "TeacherId" uuid NOT NULL,
    "SubjectId" uuid NOT NULL,
    "ClassId" uuid NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL
);


--
-- Name: users; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.users (
    "Id" uuid NOT NULL,
    "FullName" character varying(120) NOT NULL,
    "Email" character varying(200) NOT NULL,
    "PasswordHash" text NOT NULL,
    "Role" integer NOT NULL,
    "IsActive" boolean NOT NULL,
    "ClassId" uuid,
    "CreatedAt" timestamp with time zone NOT NULL,
    "UpdatedAt" timestamp with time zone NOT NULL
);


--
-- Data for Name: __EFMigrationsHistory; Type: TABLE DATA; Schema: public; Owner: -
--

INSERT INTO public."__EFMigrationsHistory" VALUES ('20260808033135_InitialCreate', '8.0.11');


--
-- Data for Name: app_settings; Type: TABLE DATA; Schema: public; Owner: -
--

INSERT INTO public.app_settings VALUES ('01e0805d-d25d-4e29-8324-32ebc366689b', 'AllowSubmissionEditBeforeDeadline', 'true', '2026-08-08 03:54:18.898835+00');


--
-- Data for Name: assignments; Type: TABLE DATA; Schema: public; Owner: -
--

INSERT INTO public.assignments VALUES ('44444444-4444-4444-4444-000000000001', 'Quadratic Equations Worksheet', 'Solve the attached set of quadratic equations and show your working.', '2026-08-15 03:54:18.898835+00', 100, 2, '11111111-1111-1111-1111-000000000001', '22222222-2222-2222-2222-000000000001', '33333333-3333-3333-3333-000000000002', '2026-08-08 03:54:18.898835+00', '2026-08-08 03:54:18.898835+00');
INSERT INTO public.assignments VALUES ('44444444-4444-4444-4444-000000000002', 'Newton''s Laws Lab Report', 'Write up the trolley experiment covering all three laws of motion.', '2026-08-18 03:54:18.898835+00', 50, 2, '11111111-1111-1111-1111-000000000001', '22222222-2222-2222-2222-000000000002', '33333333-3333-3333-3333-000000000002', '2026-08-08 03:54:18.898835+00', '2026-08-08 03:54:18.898835+00');
INSERT INTO public.assignments VALUES ('44444444-4444-4444-4444-000000000003', 'Trigonometry Problem Set', 'Complete problems 1 to 20 from chapter 6.', '2026-08-13 03:54:18.898835+00', 80, 2, '11111111-1111-1111-1111-000000000002', '22222222-2222-2222-2222-000000000003', '33333333-3333-3333-3333-000000000003', '2026-08-08 03:54:18.898835+00', '2026-08-08 03:54:18.898835+00');
INSERT INTO public.assignments VALUES ('44444444-4444-4444-4444-000000000004', 'Probability Basics (draft)', 'Introductory probability questions. Not yet published to students.', '2026-08-22 03:54:18.898835+00', 40, 1, '11111111-1111-1111-1111-000000000001', '22222222-2222-2222-2222-000000000001', '33333333-3333-3333-3333-000000000002', '2026-08-08 03:54:18.898835+00', '2026-08-08 03:54:18.898835+00');
INSERT INTO public.assignments VALUES ('44444444-4444-4444-4444-000000000005', 'Algebra Revision (closed)', 'Revision set whose deadline has already passed.', '2026-08-05 03:54:18.898835+00', 60, 2, '11111111-1111-1111-1111-000000000001', '22222222-2222-2222-2222-000000000001', '33333333-3333-3333-3333-000000000002', '2026-07-25 03:54:18.898835+00', '2026-07-25 03:54:18.898835+00');


--
-- Data for Name: classes; Type: TABLE DATA; Schema: public; Owner: -
--

INSERT INTO public.classes VALUES ('11111111-1111-1111-1111-000000000001', 'Grade 9', 'G9', '2026-08-08 03:54:19.003313+00', '2026-08-08 03:54:19.003326+00');
INSERT INTO public.classes VALUES ('11111111-1111-1111-1111-000000000002', 'Grade 10', 'G10', '2026-08-08 03:54:19.030315+00', '2026-08-08 03:54:19.030315+00');


--
-- Data for Name: subjects; Type: TABLE DATA; Schema: public; Owner: -
--

INSERT INTO public.subjects VALUES ('22222222-2222-2222-2222-000000000001', 'Mathematics', 'MATH', '11111111-1111-1111-1111-000000000001', '2026-08-08 03:54:18.898835+00', '2026-08-08 03:54:18.898835+00');
INSERT INTO public.subjects VALUES ('22222222-2222-2222-2222-000000000002', 'Physics', 'PHY', '11111111-1111-1111-1111-000000000001', '2026-08-08 03:54:18.898835+00', '2026-08-08 03:54:18.898835+00');
INSERT INTO public.subjects VALUES ('22222222-2222-2222-2222-000000000003', 'Mathematics', 'MATH', '11111111-1111-1111-1111-000000000002', '2026-08-08 03:54:18.898835+00', '2026-08-08 03:54:18.898835+00');


--
-- Data for Name: submissions; Type: TABLE DATA; Schema: public; Owner: -
--

INSERT INTO public.submissions VALUES ('55555555-5555-5555-5555-000000000002', '44444444-4444-4444-4444-000000000001', '33333333-3333-3333-3333-000000000005', 'Here are my answers. I was unsure about the last two.', NULL, '2026-08-07 21:54:18.898835+00', false, 1, NULL, NULL, '2026-08-07 21:54:18.898835+00', '2026-08-07 21:54:18.898835+00');
INSERT INTO public.submissions VALUES ('55555555-5555-5555-5555-000000000003', '44444444-4444-4444-4444-000000000005', '33333333-3333-3333-3333-000000000004', 'Apologies for the late submission, my revision answers are below.', NULL, '2026-08-07 03:54:18.898835+00', true, 1, NULL, NULL, '2026-08-07 03:54:18.898835+00', '2026-08-07 03:54:18.898835+00');
INSERT INTO public.submissions VALUES ('55555555-5555-5555-5555-000000000001', '44444444-4444-4444-4444-000000000001', '33333333-3333-3333-3333-000000000004', 'My worked solutions for all ten quadratic equations are attached below...', NULL, '2026-08-07 03:54:18.898835+00', false, 2, 50, 'Nice', '2026-08-07 03:54:18.898835+00', '2026-08-08 03:54:51.435523+00');
INSERT INTO public.submissions VALUES ('e99bdda2-fac6-412f-8639-9e78ce339299', '44444444-4444-4444-4444-000000000002', '33333333-3333-3333-3333-000000000004', 'My lab report', NULL, '2026-08-08 03:55:07.138203+00', false, 1, NULL, NULL, '2026-08-08 03:55:07.138203+00', '2026-08-08 03:55:07.138203+00');


--
-- Data for Name: teacher_assignments; Type: TABLE DATA; Schema: public; Owner: -
--

INSERT INTO public.teacher_assignments VALUES ('2637d80b-55c9-417a-b3eb-e31d61612ff1', '33333333-3333-3333-3333-000000000002', '22222222-2222-2222-2222-000000000002', '11111111-1111-1111-1111-000000000001', '2026-08-08 03:54:18.898835+00');
INSERT INTO public.teacher_assignments VALUES ('850bac24-034c-4f46-bc23-e6b51d870df6', '33333333-3333-3333-3333-000000000002', '22222222-2222-2222-2222-000000000001', '11111111-1111-1111-1111-000000000001', '2026-08-08 03:54:18.898835+00');
INSERT INTO public.teacher_assignments VALUES ('93737fb0-83ae-4ecd-bd7b-4be5021d405b', '33333333-3333-3333-3333-000000000003', '22222222-2222-2222-2222-000000000003', '11111111-1111-1111-1111-000000000002', '2026-08-08 03:54:18.898835+00');


--
-- Data for Name: users; Type: TABLE DATA; Schema: public; Owner: -
--

INSERT INTO public.users VALUES ('33333333-3333-3333-3333-000000000001', 'Md. Rafiqul Islam', 'admin@example.com', '$2a$11$pR1.wPUt3ZlAUKsjGczwBOJQGN/5IXs9dA9CgvYQQGFgGoaAGO7hS', 1, true, NULL, '2026-08-08 03:54:18.898835+00', '2026-08-08 03:54:18.898835+00');
INSERT INTO public.users VALUES ('33333333-3333-3333-3333-000000000002', 'Farhana Akter', 'teacher@example.com', '$2a$11$QTQlBiVWoHwVom1AvGTYvONnoXzoZzC/CtpxOfKnnukSK/0OaVOem', 2, true, NULL, '2026-08-08 03:54:18.898835+00', '2026-08-08 03:54:18.898835+00');
INSERT INTO public.users VALUES ('33333333-3333-3333-3333-000000000003', 'Md. Shahidul Alam', 'teacher2@example.com', '$2a$11$9Wpn1H0mm8oIEWgmnW8aBu4ZRtxXUfue9V1PxehGdaIqi9w3hhkTO', 2, true, NULL, '2026-08-08 03:54:18.898835+00', '2026-08-08 03:54:18.898835+00');
INSERT INTO public.users VALUES ('33333333-3333-3333-3333-000000000004', 'Tanvir Ahmed', 'student@example.com', '$2a$11$SH9cyxacN4Eb9F9PmOyFWu2cXzl2s95U6XXW1x9wJ8HQXK3qdDoUm', 3, true, '11111111-1111-1111-1111-000000000001', '2026-08-08 03:54:18.898835+00', '2026-08-08 03:54:18.898835+00');
INSERT INTO public.users VALUES ('33333333-3333-3333-3333-000000000005', 'Sadia Islam', 'student2@example.com', '$2a$11$M4368n9hkHtWdw69xYILi.m77cCX.FvK3mO2GXQUGDJmoO/rXShsK', 3, true, '11111111-1111-1111-1111-000000000001', '2026-08-08 03:54:18.898835+00', '2026-08-08 03:54:18.898835+00');
INSERT INTO public.users VALUES ('33333333-3333-3333-3333-000000000006', 'Rakibul Hasan', 'student3@example.com', '$2a$11$nGaWJHw6nagPA3GvvxDqJuktkw..5W4y5lgfTL.6s2fcg68If85Y.', 3, true, '11111111-1111-1111-1111-000000000002', '2026-08-08 03:54:18.898835+00', '2026-08-08 03:54:18.898835+00');
INSERT INTO public.users VALUES ('33333333-3333-3333-3333-000000000007', 'Mst. Nusrat Jahan', 'student4@example.com', '$2a$11$MtfxoEZTm0TSPYj0kzSfBO.kTzXBkN0Ay3QKvNqcjgCCDDCB9U196', 3, true, '11111111-1111-1111-1111-000000000002', '2026-08-08 03:54:18.898835+00', '2026-08-08 03:54:18.898835+00');


--
-- Name: __EFMigrationsHistory PK___EFMigrationsHistory; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."__EFMigrationsHistory"
    ADD CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId");


--
-- Name: app_settings PK_app_settings; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.app_settings
    ADD CONSTRAINT "PK_app_settings" PRIMARY KEY ("Id");


--
-- Name: assignments PK_assignments; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.assignments
    ADD CONSTRAINT "PK_assignments" PRIMARY KEY ("Id");


--
-- Name: classes PK_classes; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.classes
    ADD CONSTRAINT "PK_classes" PRIMARY KEY ("Id");


--
-- Name: subjects PK_subjects; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.subjects
    ADD CONSTRAINT "PK_subjects" PRIMARY KEY ("Id");


--
-- Name: submissions PK_submissions; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.submissions
    ADD CONSTRAINT "PK_submissions" PRIMARY KEY ("Id");


--
-- Name: teacher_assignments PK_teacher_assignments; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.teacher_assignments
    ADD CONSTRAINT "PK_teacher_assignments" PRIMARY KEY ("Id");


--
-- Name: users PK_users; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.users
    ADD CONSTRAINT "PK_users" PRIMARY KEY ("Id");


--
-- Name: IX_app_settings_Key; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX "IX_app_settings_Key" ON public.app_settings USING btree ("Key");


--
-- Name: IX_assignments_ClassId_SubjectId; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX "IX_assignments_ClassId_SubjectId" ON public.assignments USING btree ("ClassId", "SubjectId");


--
-- Name: IX_assignments_CreatedByTeacherId; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX "IX_assignments_CreatedByTeacherId" ON public.assignments USING btree ("CreatedByTeacherId");


--
-- Name: IX_assignments_SubjectId; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX "IX_assignments_SubjectId" ON public.assignments USING btree ("SubjectId");


--
-- Name: IX_classes_Code; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX "IX_classes_Code" ON public.classes USING btree ("Code");


--
-- Name: IX_subjects_ClassId_Code; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX "IX_subjects_ClassId_Code" ON public.subjects USING btree ("ClassId", "Code");


--
-- Name: IX_submissions_AssignmentId_StudentId; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX "IX_submissions_AssignmentId_StudentId" ON public.submissions USING btree ("AssignmentId", "StudentId");


--
-- Name: IX_submissions_StudentId; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX "IX_submissions_StudentId" ON public.submissions USING btree ("StudentId");


--
-- Name: IX_teacher_assignments_ClassId; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX "IX_teacher_assignments_ClassId" ON public.teacher_assignments USING btree ("ClassId");


--
-- Name: IX_teacher_assignments_SubjectId; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX "IX_teacher_assignments_SubjectId" ON public.teacher_assignments USING btree ("SubjectId");


--
-- Name: IX_teacher_assignments_TeacherId_SubjectId_ClassId; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX "IX_teacher_assignments_TeacherId_SubjectId_ClassId" ON public.teacher_assignments USING btree ("TeacherId", "SubjectId", "ClassId");


--
-- Name: IX_users_ClassId; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX "IX_users_ClassId" ON public.users USING btree ("ClassId");


--
-- Name: IX_users_Email; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX "IX_users_Email" ON public.users USING btree ("Email");


--
-- Name: assignments FK_assignments_classes_ClassId; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.assignments
    ADD CONSTRAINT "FK_assignments_classes_ClassId" FOREIGN KEY ("ClassId") REFERENCES public.classes("Id") ON DELETE RESTRICT;


--
-- Name: assignments FK_assignments_subjects_SubjectId; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.assignments
    ADD CONSTRAINT "FK_assignments_subjects_SubjectId" FOREIGN KEY ("SubjectId") REFERENCES public.subjects("Id") ON DELETE RESTRICT;


--
-- Name: assignments FK_assignments_users_CreatedByTeacherId; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.assignments
    ADD CONSTRAINT "FK_assignments_users_CreatedByTeacherId" FOREIGN KEY ("CreatedByTeacherId") REFERENCES public.users("Id") ON DELETE RESTRICT;


--
-- Name: subjects FK_subjects_classes_ClassId; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.subjects
    ADD CONSTRAINT "FK_subjects_classes_ClassId" FOREIGN KEY ("ClassId") REFERENCES public.classes("Id") ON DELETE RESTRICT;


--
-- Name: submissions FK_submissions_assignments_AssignmentId; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.submissions
    ADD CONSTRAINT "FK_submissions_assignments_AssignmentId" FOREIGN KEY ("AssignmentId") REFERENCES public.assignments("Id") ON DELETE RESTRICT;


--
-- Name: submissions FK_submissions_users_StudentId; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.submissions
    ADD CONSTRAINT "FK_submissions_users_StudentId" FOREIGN KEY ("StudentId") REFERENCES public.users("Id") ON DELETE RESTRICT;


--
-- Name: teacher_assignments FK_teacher_assignments_classes_ClassId; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.teacher_assignments
    ADD CONSTRAINT "FK_teacher_assignments_classes_ClassId" FOREIGN KEY ("ClassId") REFERENCES public.classes("Id") ON DELETE RESTRICT;


--
-- Name: teacher_assignments FK_teacher_assignments_subjects_SubjectId; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.teacher_assignments
    ADD CONSTRAINT "FK_teacher_assignments_subjects_SubjectId" FOREIGN KEY ("SubjectId") REFERENCES public.subjects("Id") ON DELETE RESTRICT;


--
-- Name: teacher_assignments FK_teacher_assignments_users_TeacherId; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.teacher_assignments
    ADD CONSTRAINT "FK_teacher_assignments_users_TeacherId" FOREIGN KEY ("TeacherId") REFERENCES public.users("Id") ON DELETE RESTRICT;


--
-- Name: users FK_users_classes_ClassId; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.users
    ADD CONSTRAINT "FK_users_classes_ClassId" FOREIGN KEY ("ClassId") REFERENCES public.classes("Id") ON DELETE RESTRICT;


--
-- PostgreSQL database dump complete
--


