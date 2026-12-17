-- MySQL dump 10.13  Distrib 8.0.46, for Win64 (x86_64)
--
-- Host: localhost    Database: church_organization_db
-- ------------------------------------------------------
-- Server version	8.0.46

/*!40101 SET @OLD_CHARACTER_SET_CLIENT=@@CHARACTER_SET_CLIENT */;
/*!40101 SET @OLD_CHARACTER_SET_RESULTS=@@CHARACTER_SET_RESULTS */;
/*!40101 SET @OLD_COLLATION_CONNECTION=@@COLLATION_CONNECTION */;
/*!50503 SET NAMES utf8 */;
/*!40103 SET @OLD_TIME_ZONE=@@TIME_ZONE */;
/*!40103 SET TIME_ZONE='+00:00' */;
/*!40014 SET @OLD_UNIQUE_CHECKS=@@UNIQUE_CHECKS, UNIQUE_CHECKS=0 */;
/*!40014 SET @OLD_FOREIGN_KEY_CHECKS=@@FOREIGN_KEY_CHECKS, FOREIGN_KEY_CHECKS=0 */;
/*!40101 SET @OLD_SQL_MODE=@@SQL_MODE, SQL_MODE='NO_AUTO_VALUE_ON_ZERO' */;
/*!40111 SET @OLD_SQL_NOTES=@@SQL_NOTES, SQL_NOTES=0 */;

--
-- Table structure for table `activity_attendance`
--

DROP TABLE IF EXISTS `activity_attendance`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `activity_attendance` (
  `attendance_id` int NOT NULL AUTO_INCREMENT,
  `activity_id` int NOT NULL,
  `member_id` int NOT NULL,
  `attendance_status` enum('Present','Absent','Late','Excused') CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci NOT NULL DEFAULT 'Present',
  `time_in` time DEFAULT NULL,
  `time_out` time DEFAULT NULL,
  `remarks` varchar(500) COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  `recorded_by` int DEFAULT NULL,
  `marked_at` timestamp NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  PRIMARY KEY (`attendance_id`),
  UNIQUE KEY `uq_activity_attendance_activity_member` (`activity_id`,`member_id`),
  KEY `ix_activity_attendance_member` (`member_id`),
  KEY `ix_activity_attendance_status` (`activity_id`,`attendance_status`),
  KEY `ix_activity_attendance_recorder` (`recorded_by`),
  CONSTRAINT `fk_activity_attendance_activity` FOREIGN KEY (`activity_id`) REFERENCES `church_activities` (`activity_id`) ON DELETE CASCADE,
  CONSTRAINT `fk_activity_attendance_member` FOREIGN KEY (`member_id`) REFERENCES `members` (`member_id`) ON DELETE CASCADE,
  CONSTRAINT `fk_activity_attendance_recorder` FOREIGN KEY (`recorded_by`) REFERENCES `users` (`user_id`) ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `activity_attendance`
--

LOCK TABLES `activity_attendance` WRITE;
/*!40000 ALTER TABLE `activity_attendance` DISABLE KEYS */;
/*!40000 ALTER TABLE `activity_attendance` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `activity_participants`
--

DROP TABLE IF EXISTS `activity_participants`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `activity_participants` (
  `participant_id` int NOT NULL AUTO_INCREMENT,
  `activity_id` int NOT NULL,
  `member_id` int NOT NULL,
  `status` enum('Registered','Cancelled') COLLATE utf8mb4_unicode_ci NOT NULL DEFAULT 'Registered',
  `registered_at` timestamp NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`participant_id`),
  UNIQUE KEY `uq_activity_participants_activity_member` (`activity_id`,`member_id`),
  KEY `ix_activity_participants_member` (`member_id`),
  CONSTRAINT `fk_activity_participants_activity` FOREIGN KEY (`activity_id`) REFERENCES `church_activities` (`activity_id`) ON DELETE CASCADE,
  CONSTRAINT `fk_activity_participants_member` FOREIGN KEY (`member_id`) REFERENCES `members` (`member_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `activity_participants`
--

LOCK TABLES `activity_participants` WRITE;
/*!40000 ALTER TABLE `activity_participants` DISABLE KEYS */;
/*!40000 ALTER TABLE `activity_participants` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `activity_types`
--

DROP TABLE IF EXISTS `activity_types`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `activity_types` (
  `activity_type_id` int NOT NULL AUTO_INCREMENT,
  `type_name` varchar(100) COLLATE utf8mb4_unicode_ci NOT NULL,
  `description` varchar(255) COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  `is_active` tinyint(1) NOT NULL DEFAULT '1',
  PRIMARY KEY (`activity_type_id`),
  UNIQUE KEY `uq_activity_types_name` (`type_name`)
) ENGINE=InnoDB AUTO_INCREMENT=2 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `activity_types`
--

LOCK TABLES `activity_types` WRITE;
/*!40000 ALTER TABLE `activity_types` DISABLE KEYS */;
INSERT INTO `activity_types` VALUES (1,'Bible Study',NULL,1);
/*!40000 ALTER TABLE `activity_types` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `audit_logs`
--

DROP TABLE IF EXISTS `audit_logs`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `audit_logs` (
  `log_id` bigint NOT NULL AUTO_INCREMENT,
  `user_id` int DEFAULT NULL,
  `module` varchar(100) COLLATE utf8mb4_unicode_ci NOT NULL,
  `action` varchar(100) COLLATE utf8mb4_unicode_ci NOT NULL,
  `description` text COLLATE utf8mb4_unicode_ci,
  `record_id` varchar(100) COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  `previous_value` longtext COLLATE utf8mb4_unicode_ci,
  `new_value` longtext COLLATE utf8mb4_unicode_ci,
  `created_at` datetime NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`log_id`),
  KEY `ix_audit_logs_created_at` (`created_at`),
  KEY `ix_audit_logs_user_id` (`user_id`),
  CONSTRAINT `fk_audit_logs_user` FOREIGN KEY (`user_id`) REFERENCES `users` (`user_id`) ON DELETE SET NULL
) ENGINE=InnoDB AUTO_INCREMENT=42 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `audit_logs`
--

LOCK TABLES `audit_logs` WRITE;
/*!40000 ALTER TABLE `audit_logs` DISABLE KEYS */;
INSERT INTO `audit_logs` VALUES (1,NULL,'Account','Initial Admin Setup','The first administrator account was created.',NULL,NULL,NULL,'2026-12-02 22:58:05'),(2,NULL,'Account','Login','User \'Admin\' logged in.',NULL,NULL,NULL,'2026-12-02 22:59:12'),(3,1,'Account','Logout','User \'Admin\' logged out.',NULL,NULL,NULL,'2026-12-02 23:01:49'),(4,NULL,'Account','Login','User \'demo.attendance\' logged in.',NULL,NULL,NULL,'2026-12-02 23:04:18'),(5,5,'Account','Logout','User \'demo.attendance\' logged out.',NULL,NULL,NULL,'2026-12-02 23:04:49'),(6,NULL,'Account','Login','User \'demo.admin\' logged in.',NULL,NULL,NULL,'2026-12-02 23:10:16'),(7,2,'User Management','Toggle Account','Toggled active status for user ID 1.','1','{\"IsActive\":true}','{\"IsActive\":false}','2026-12-02 23:10:27'),(8,2,'Account','Logout','User \'demo.admin\' logged out.',NULL,NULL,NULL,'2026-12-02 23:10:31'),(9,NULL,'Account','Login','User \'demo.admin\' logged in.',NULL,NULL,NULL,'2026-12-03 02:41:43'),(10,2,'Account','Logout','User \'demo.admin\' logged out.',NULL,NULL,NULL,'2026-12-03 02:41:59'),(11,NULL,'Account','Demo Login','Demo role \'Admin\' started.',NULL,NULL,NULL,'2026-12-08 19:48:23'),(12,2,'Account','Demo Role Switch','Demo role \'Attendance Officer\' started.',NULL,NULL,NULL,'2026-12-08 19:48:29'),(13,5,'Account','Demo Role Switch','Demo role \'Membership Officer\' started.',NULL,NULL,NULL,'2026-12-08 19:48:34'),(14,3,'Account','Demo Role Switch','Demo role \'Activity Coordinator\' started.',NULL,NULL,NULL,'2026-12-08 19:48:57'),(15,4,'Account','Demo Role Switch','Demo role \'Activity Coordinator\' started.',NULL,NULL,NULL,'2026-12-08 19:56:36'),(16,4,'Account','Demo Role Switch','Demo role \'Management\' started.',NULL,NULL,NULL,'2026-12-08 19:56:46'),(17,8,'Account','Demo Role Switch','Demo role \'Admin\' started.',NULL,NULL,NULL,'2026-12-08 19:59:10'),(18,2,'Account','Demo Role Switch','Demo role \'Admin\' started.',NULL,NULL,NULL,'2026-12-08 20:07:47'),(19,2,'Page Action','POST','/MemberTypes completed with status 302.',NULL,NULL,NULL,'2026-12-08 20:19:53'),(20,2,'Page Action','POST','/Members/Create completed with status 200.',NULL,NULL,NULL,'2026-12-08 20:21:20'),(21,2,'Page Action','POST','/Members/Create completed with status 200.',NULL,NULL,NULL,'2026-12-08 20:22:18'),(22,2,'Page Action','POST','/Members/Create completed with status 200.',NULL,NULL,NULL,'2026-12-08 20:22:35'),(23,2,'Account','Demo Role Switch','Demo role \'Admin\' started.',NULL,NULL,NULL,'2026-12-08 20:27:58'),(24,2,'Page Action','POST','/Members/Create completed with status 200.',NULL,NULL,NULL,'2026-12-08 20:29:01'),(25,2,'Members','Create','Created member \'1\'.','1',NULL,'{\"MembershipNumber\":\"1\",\"FirstName\":\"Sample\",\"MiddleName\":\"c\",\"LastName\":\"User\",\"ContactNumber\":\"12345678\",\"Email\":\"Sample@email.com\",\"Address\":\"sample location\",\"DateOfBirth\":\"1998-03-03T00:00:00\",\"Sex\":\"Male\",\"EmergencyContactName\":\"Sample Contact\",\"EmergencyContactNumber\":\"32165487\",\"Remarks\":\"New\",\"MemberTypeId\":1,\"DateJoined\":\"2026-12-08T00:00:00\",\"MembershipStatus\":\"Active\"}','2026-12-08 20:29:32'),(26,2,'Groups','Create','Created group \'Group Leader\'.','1',NULL,'{\"GroupName\":\"Group Leader\",\"Description\":null,\"LeaderName\":\"Sample c User\"}','2026-12-08 20:47:26'),(27,2,'Groups','Create','Created group \'Volunteer\'.','2',NULL,'{\"GroupName\":\"Volunteer\",\"Description\":null,\"LeaderName\":null}','2026-12-08 21:01:16'),(28,2,'Groups','Create','Created group \'Missionary\'.','3',NULL,'{\"GroupName\":\"Missionary\",\"Description\":null,\"LeaderName\":null}','2026-12-08 21:01:30'),(29,2,'Account','Logout','User \'demo.admin\' logged out.',NULL,NULL,NULL,'2026-12-08 21:10:38'),(30,NULL,'Account','Demo Login','Demo role \'Admin\' started.',NULL,NULL,NULL,'2026-12-08 21:11:21'),(31,2,'Group Assignments','Update','Updated member assignments for group ID 1.','1','[]','[1]','2026-12-08 21:12:49'),(32,2,'Group Assignments','Update','Updated member assignments for group ID 2.','2','[]','[1]','2026-12-08 21:13:05'),(33,2,'Groups','Delete','Deleted group \'Missionary\' and its member assignments.','3','{\"Group\":{\"GroupId\":3,\"GroupName\":\"Missionary\",\"Description\":null,\"LeaderName\":null},\"MemberIds\":[]}',NULL,'2026-12-08 22:19:14'),(34,2,'Groups','Delete','Deleted group \'Group Leader\' and its member assignments.','1','{\"Group\":{\"GroupId\":1,\"GroupName\":\"Group Leader\",\"Description\":null,\"LeaderName\":\"Sample c User\"},\"MemberIds\":[1]}',NULL,'2026-12-08 22:19:22'),(35,2,'Page Action','POST','/Categories completed with status 302.',NULL,NULL,NULL,'2026-12-08 22:21:10'),(36,NULL,'Account','Demo Login','Demo role \'Admin\' started.',NULL,NULL,NULL,'2026-12-08 23:20:14'),(37,NULL,'Account','Demo Login','Demo role \'Admin\' started.',NULL,NULL,NULL,'2026-12-09 00:52:54'),(38,2,'Page Action','POST','/Categories completed with status 302.',NULL,NULL,NULL,'2026-12-09 00:57:23'),(39,NULL,'Account','Demo Login','Demo role \'Admin\' started.',NULL,NULL,NULL,'2026-12-09 01:54:10'),(40,NULL,'Account','Demo Login','Demo role \'Admin\' started.',NULL,NULL,NULL,'2026-12-09 02:12:56'),(41,2,'Page Action','POST','/ActivityTypes completed with status 302.',NULL,NULL,NULL,'2026-12-09 02:32:06');
/*!40000 ALTER TABLE `audit_logs` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `church_activities`
--

DROP TABLE IF EXISTS `church_activities`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `church_activities` (
  `activity_id` int NOT NULL AUTO_INCREMENT,
  `activity_type_id` int DEFAULT NULL,
  `activity_number` varchar(30) COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  `expected_participants` int DEFAULT NULL,
  `title` varchar(150) COLLATE utf8mb4_unicode_ci NOT NULL,
  `description` text COLLATE utf8mb4_unicode_ci,
  `start_datetime` datetime NOT NULL,
  `end_datetime` datetime DEFAULT NULL,
  `location` varchar(255) COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  `organizer` varchar(150) COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  `status` enum('Planned','Scheduled','Ongoing','Completed','Cancelled') COLLATE utf8mb4_unicode_ci NOT NULL DEFAULT 'Scheduled',
  `created_at` timestamp NULL DEFAULT CURRENT_TIMESTAMP,
  `updated_at` timestamp NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  PRIMARY KEY (`activity_id`),
  UNIQUE KEY `uq_church_activities_number` (`activity_number`),
  KEY `ix_church_activities_schedule` (`start_datetime`,`status`),
  KEY `ix_church_activities_type` (`activity_type_id`),
  CONSTRAINT `fk_church_activities_type` FOREIGN KEY (`activity_type_id`) REFERENCES `activity_types` (`activity_type_id`) ON DELETE SET NULL,
  CONSTRAINT `chk_church_activities_expected` CHECK (((`expected_participants` is null) or (`expected_participants` >= 0)))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `church_activities`
--

LOCK TABLES `church_activities` WRITE;
/*!40000 ALTER TABLE `church_activities` DISABLE KEYS */;
/*!40000 ALTER TABLE `church_activities` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `church_announcements`
--

DROP TABLE IF EXISTS `church_announcements`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `church_announcements` (
  `announcement_id` int NOT NULL AUTO_INCREMENT,
  `title` varchar(200) COLLATE utf8mb4_unicode_ci NOT NULL,
  `content` mediumtext COLLATE utf8mb4_unicode_ci NOT NULL,
  `author` varchar(150) COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  `status` enum('Draft','Published','Archived') COLLATE utf8mb4_unicode_ci NOT NULL DEFAULT 'Draft',
  `publish_date` datetime DEFAULT NULL,
  `created_at` timestamp NULL DEFAULT CURRENT_TIMESTAMP,
  `updated_at` timestamp NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  PRIMARY KEY (`announcement_id`),
  KEY `ix_church_announcements_publication` (`status`,`publish_date`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `church_announcements`
--

LOCK TABLES `church_announcements` WRITE;
/*!40000 ALTER TABLE `church_announcements` DISABLE KEYS */;
/*!40000 ALTER TABLE `church_announcements` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `church_events`
--

DROP TABLE IF EXISTS `church_events`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `church_events` (
  `event_id` int NOT NULL AUTO_INCREMENT,
  `title` varchar(150) COLLATE utf8mb4_unicode_ci NOT NULL,
  `event_type` varchar(100) COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  `description` text COLLATE utf8mb4_unicode_ci,
  `start_datetime` datetime NOT NULL,
  `end_datetime` datetime DEFAULT NULL,
  `location` varchar(255) COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  `organizer` varchar(150) COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  `capacity` int DEFAULT NULL,
  `registration_fee` decimal(12,2) NOT NULL DEFAULT '0.00',
  `registration_open` tinyint(1) NOT NULL DEFAULT '1',
  `status` enum('Scheduled','Completed','Cancelled') COLLATE utf8mb4_unicode_ci NOT NULL DEFAULT 'Scheduled',
  `created_at` timestamp NULL DEFAULT CURRENT_TIMESTAMP,
  `updated_at` timestamp NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  PRIMARY KEY (`event_id`),
  KEY `ix_church_events_schedule` (`start_datetime`,`status`),
  CONSTRAINT `chk_church_events_capacity` CHECK (((`capacity` is null) or (`capacity` > 0))),
  CONSTRAINT `chk_church_events_registration_fee` CHECK ((`registration_fee` >= 0))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `church_events`
--

LOCK TABLES `church_events` WRITE;
/*!40000 ALTER TABLE `church_events` DISABLE KEYS */;
/*!40000 ALTER TABLE `church_events` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `church_groups`
--

DROP TABLE IF EXISTS `church_groups`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `church_groups` (
  `group_id` int NOT NULL AUTO_INCREMENT,
  `group_name` varchar(100) COLLATE utf8mb4_unicode_ci NOT NULL,
  `description` varchar(255) COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  `leader_name` varchar(150) COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  `created_at` timestamp NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`group_id`),
  UNIQUE KEY `uq_church_groups_name` (`group_name`)
) ENGINE=InnoDB AUTO_INCREMENT=4 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `church_groups`
--

LOCK TABLES `church_groups` WRITE;
/*!40000 ALTER TABLE `church_groups` DISABLE KEYS */;
INSERT INTO `church_groups` VALUES (2,'Volunteer',NULL,NULL,'2026-12-08 13:01:16');
/*!40000 ALTER TABLE `church_groups` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `contribution_types`
--

DROP TABLE IF EXISTS `contribution_types`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `contribution_types` (
  `contribution_type_id` int NOT NULL AUTO_INCREMENT,
  `type_name` varchar(100) COLLATE utf8mb4_unicode_ci NOT NULL,
  `description` varchar(255) COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  `is_active` tinyint(1) NOT NULL DEFAULT '1',
  `created_at` timestamp NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`contribution_type_id`),
  UNIQUE KEY `uq_contribution_types_name` (`type_name`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `contribution_types`
--

LOCK TABLES `contribution_types` WRITE;
/*!40000 ALTER TABLE `contribution_types` DISABLE KEYS */;
/*!40000 ALTER TABLE `contribution_types` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `contributions`
--

DROP TABLE IF EXISTS `contributions`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `contributions` (
  `contribution_id` int NOT NULL AUTO_INCREMENT,
  `receipt_number` varchar(40) COLLATE utf8mb4_unicode_ci NOT NULL,
  `member_id` int NOT NULL,
  `contribution_type_id` int NOT NULL,
  `amount` decimal(12,2) NOT NULL,
  `contribution_date` datetime NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `payment_method` varchar(50) COLLATE utf8mb4_unicode_ci NOT NULL DEFAULT 'Cash',
  `notes` varchar(500) COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  `received_by` varchar(150) COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  `created_at` timestamp NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`contribution_id`),
  UNIQUE KEY `uq_contributions_receipt_number` (`receipt_number`),
  KEY `ix_contributions_member` (`member_id`),
  KEY `ix_contributions_type_date` (`contribution_type_id`,`contribution_date`),
  KEY `ix_contributions_date` (`contribution_date`),
  CONSTRAINT `fk_contributions_member` FOREIGN KEY (`member_id`) REFERENCES `members` (`member_id`) ON DELETE RESTRICT,
  CONSTRAINT `fk_contributions_type` FOREIGN KEY (`contribution_type_id`) REFERENCES `contribution_types` (`contribution_type_id`) ON DELETE RESTRICT,
  CONSTRAINT `chk_contributions_amount` CHECK ((`amount` > 0)),
  CONSTRAINT `chk_contributions_payment_method` CHECK ((`payment_method` in (_utf8mb4'Cash',_utf8mb4'Bank Transfer',_utf8mb4'Check',_utf8mb4'E-Wallet',_utf8mb4'GCash',_utf8mb4'Other')))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `contributions`
--

LOCK TABLES `contributions` WRITE;
/*!40000 ALTER TABLE `contributions` DISABLE KEYS */;
/*!40000 ALTER TABLE `contributions` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `event_participants`
--

DROP TABLE IF EXISTS `event_participants`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `event_participants` (
  `participant_id` int NOT NULL AUTO_INCREMENT,
  `event_id` int NOT NULL,
  `member_id` int NOT NULL,
  `attendance_status` enum('Registered','Present','Absent','Cancelled') COLLATE utf8mb4_unicode_ci NOT NULL DEFAULT 'Registered',
  `registered_at` timestamp NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`participant_id`),
  UNIQUE KEY `uq_event_participants_event_member` (`event_id`,`member_id`),
  KEY `ix_event_participants_member` (`member_id`),
  KEY `ix_event_participants_status` (`event_id`,`attendance_status`),
  CONSTRAINT `fk_event_participants_event` FOREIGN KEY (`event_id`) REFERENCES `church_events` (`event_id`) ON DELETE CASCADE,
  CONSTRAINT `fk_event_participants_member` FOREIGN KEY (`member_id`) REFERENCES `members` (`member_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `event_participants`
--

LOCK TABLES `event_participants` WRITE;
/*!40000 ALTER TABLE `event_participants` DISABLE KEYS */;
/*!40000 ALTER TABLE `event_participants` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `member_categories`
--

DROP TABLE IF EXISTS `member_categories`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `member_categories` (
  `category_id` int NOT NULL AUTO_INCREMENT,
  `category_name` varchar(100) COLLATE utf8mb4_unicode_ci NOT NULL,
  `description` varchar(255) COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  `created_at` timestamp NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`category_id`),
  UNIQUE KEY `uq_member_categories_name` (`category_name`)
) ENGINE=InnoDB AUTO_INCREMENT=2 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `member_categories`
--

LOCK TABLES `member_categories` WRITE;
/*!40000 ALTER TABLE `member_categories` DISABLE KEYS */;
INSERT INTO `member_categories` VALUES (1,'Choir','singers','2026-12-08 14:21:10');
/*!40000 ALTER TABLE `member_categories` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `member_category_assignments`
--

DROP TABLE IF EXISTS `member_category_assignments`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `member_category_assignments` (
  `member_id` int NOT NULL,
  `category_id` int NOT NULL,
  `assigned_at` timestamp NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`member_id`,`category_id`),
  KEY `ix_member_category_assignments_category` (`category_id`),
  CONSTRAINT `fk_member_category_assignments_category` FOREIGN KEY (`category_id`) REFERENCES `member_categories` (`category_id`) ON DELETE CASCADE,
  CONSTRAINT `fk_member_category_assignments_member` FOREIGN KEY (`member_id`) REFERENCES `members` (`member_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `member_category_assignments`
--

LOCK TABLES `member_category_assignments` WRITE;
/*!40000 ALTER TABLE `member_category_assignments` DISABLE KEYS */;
INSERT INTO `member_category_assignments` VALUES (1,1,'2026-12-08 16:57:23');
/*!40000 ALTER TABLE `member_category_assignments` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `member_group_history`
--

DROP TABLE IF EXISTS `member_group_history`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `member_group_history` (
  `history_id` bigint NOT NULL AUTO_INCREMENT,
  `member_id` int NOT NULL,
  `group_id` int DEFAULT NULL,
  `group_name` varchar(100) COLLATE utf8mb4_unicode_ci NOT NULL,
  `assigned_at` datetime NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `removed_at` datetime DEFAULT NULL,
  `assigned_by_user_id` int DEFAULT NULL,
  `removed_by_user_id` int DEFAULT NULL,
  PRIMARY KEY (`history_id`),
  KEY `ix_member_group_history_member` (`member_id`,`assigned_at`),
  KEY `ix_member_group_history_group` (`group_id`,`removed_at`),
  KEY `fk_member_group_history_assigned_by` (`assigned_by_user_id`),
  KEY `fk_member_group_history_removed_by` (`removed_by_user_id`),
  CONSTRAINT `fk_member_group_history_assigned_by` FOREIGN KEY (`assigned_by_user_id`) REFERENCES `users` (`user_id`) ON DELETE SET NULL,
  CONSTRAINT `fk_member_group_history_group` FOREIGN KEY (`group_id`) REFERENCES `church_groups` (`group_id`) ON DELETE SET NULL,
  CONSTRAINT `fk_member_group_history_member` FOREIGN KEY (`member_id`) REFERENCES `members` (`member_id`) ON DELETE CASCADE,
  CONSTRAINT `fk_member_group_history_removed_by` FOREIGN KEY (`removed_by_user_id`) REFERENCES `users` (`user_id`) ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `member_group_history`
--

LOCK TABLES `member_group_history` WRITE;
/*!40000 ALTER TABLE `member_group_history` DISABLE KEYS */;
/*!40000 ALTER TABLE `member_group_history` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `member_groups`
--

DROP TABLE IF EXISTS `member_groups`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `member_groups` (
  `member_id` int NOT NULL,
  `group_id` int NOT NULL,
  `joined_at` timestamp NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`member_id`,`group_id`),
  KEY `ix_member_groups_group` (`group_id`),
  CONSTRAINT `fk_member_groups_group` FOREIGN KEY (`group_id`) REFERENCES `church_groups` (`group_id`) ON DELETE CASCADE,
  CONSTRAINT `fk_member_groups_member` FOREIGN KEY (`member_id`) REFERENCES `members` (`member_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `member_groups`
--

LOCK TABLES `member_groups` WRITE;
/*!40000 ALTER TABLE `member_groups` DISABLE KEYS */;
INSERT INTO `member_groups` VALUES (1,2,'2026-12-08 13:13:05');
/*!40000 ALTER TABLE `member_groups` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `member_types`
--

DROP TABLE IF EXISTS `member_types`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `member_types` (
  `member_type_id` int NOT NULL AUTO_INCREMENT,
  `type_name` varchar(100) COLLATE utf8mb4_unicode_ci NOT NULL,
  `description` varchar(255) COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  `is_active` tinyint(1) NOT NULL DEFAULT '1',
  PRIMARY KEY (`member_type_id`),
  UNIQUE KEY `uq_member_types_name` (`type_name`)
) ENGINE=InnoDB AUTO_INCREMENT=2 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `member_types`
--

LOCK TABLES `member_types` WRITE;
/*!40000 ALTER TABLE `member_types` DISABLE KEYS */;
INSERT INTO `member_types` VALUES (1,'New Member','Newly recruited member of the organization',1);
/*!40000 ALTER TABLE `member_types` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `members`
--

DROP TABLE IF EXISTS `members`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `members` (
  `member_id` int NOT NULL AUTO_INCREMENT,
  `membership_number` varchar(20) COLLATE utf8mb4_unicode_ci NOT NULL,
  `member_type_id` int DEFAULT NULL,
  `first_name` varchar(100) COLLATE utf8mb4_unicode_ci NOT NULL,
  `middle_name` varchar(100) COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  `last_name` varchar(100) COLLATE utf8mb4_unicode_ci NOT NULL,
  `contact_number` varchar(20) COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  `email` varchar(150) COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  `address` varchar(255) COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  `date_of_birth` date DEFAULT NULL,
  `sex` varchar(30) COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  `emergency_contact_name` varchar(150) COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  `emergency_contact_number` varchar(30) COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  `remarks` text COLLATE utf8mb4_unicode_ci,
  `date_joined` date NOT NULL,
  `membership_status` enum('Active','Inactive') COLLATE utf8mb4_unicode_ci NOT NULL DEFAULT 'Active',
  `created_at` timestamp NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`member_id`),
  UNIQUE KEY `uq_members_membership_number` (`membership_number`),
  KEY `ix_members_status_name` (`membership_status`,`last_name`,`first_name`),
  KEY `ix_members_member_type` (`member_type_id`),
  CONSTRAINT `fk_members_member_type` FOREIGN KEY (`member_type_id`) REFERENCES `member_types` (`member_type_id`) ON DELETE SET NULL
) ENGINE=InnoDB AUTO_INCREMENT=2 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `members`
--

LOCK TABLES `members` WRITE;
/*!40000 ALTER TABLE `members` DISABLE KEYS */;
INSERT INTO `members` VALUES (1,'1',1,'Sample','c','User','12345678','Sample@email.com','sample location','1998-03-03','Male','Sample Contact','32165487','New','2026-12-08','Active','2026-12-08 12:29:32');
/*!40000 ALTER TABLE `members` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `notifications`
--

DROP TABLE IF EXISTS `notifications`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `notifications` (
  `notification_id` bigint NOT NULL AUTO_INCREMENT,
  `user_id` int DEFAULT NULL,
  `title` varchar(150) COLLATE utf8mb4_unicode_ci NOT NULL,
  `message` text COLLATE utf8mb4_unicode_ci NOT NULL,
  `is_read` tinyint(1) NOT NULL DEFAULT '0',
  `created_at` datetime NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`notification_id`),
  KEY `ix_notifications_user_read` (`user_id`,`is_read`,`created_at`),
  CONSTRAINT `fk_notifications_user` FOREIGN KEY (`user_id`) REFERENCES `users` (`user_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `notifications`
--

LOCK TABLES `notifications` WRITE;
/*!40000 ALTER TABLE `notifications` DISABLE KEYS */;
/*!40000 ALTER TABLE `notifications` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `roles`
--

DROP TABLE IF EXISTS `roles`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `roles` (
  `role_name` varchar(40) COLLATE utf8mb4_unicode_ci NOT NULL,
  `description` varchar(255) COLLATE utf8mb4_unicode_ci NOT NULL,
  PRIMARY KEY (`role_name`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `roles`
--

LOCK TABLES `roles` WRITE;
/*!40000 ALTER TABLE `roles` DISABLE KEYS */;
INSERT INTO `roles` VALUES ('Activity Coordinator','Activity setup, participants, and schedules.'),('Admin','Full system administration.'),('Attendance Officer','Activity attendance.'),('Event Coordinator','Events, registration, and attendance.'),('Finance Officer','Contributions and financial reports.'),('Management','Organization and management reports.'),('Membership Officer','Members, categories, and groups.');
/*!40000 ALTER TABLE `roles` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `users`
--

DROP TABLE IF EXISTS `users`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `users` (
  `user_id` int NOT NULL AUTO_INCREMENT,
  `username` varchar(50) COLLATE utf8mb4_unicode_ci NOT NULL,
  `full_name` varchar(150) COLLATE utf8mb4_unicode_ci NOT NULL,
  `password_hash` varchar(500) COLLATE utf8mb4_unicode_ci NOT NULL,
  `security_stamp` varchar(64) COLLATE utf8mb4_unicode_ci NOT NULL DEFAULT 'UNSET',
  `role` varchar(40) COLLATE utf8mb4_unicode_ci NOT NULL DEFAULT 'Membership Officer',
  `member_id` int DEFAULT NULL,
  `is_active` tinyint(1) NOT NULL DEFAULT '1',
  `created_at` datetime NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`user_id`),
  UNIQUE KEY `uq_users_username` (`username`),
  UNIQUE KEY `uq_users_member` (`member_id`),
  KEY `ix_users_role` (`role`),
  CONSTRAINT `fk_users_member` FOREIGN KEY (`member_id`) REFERENCES `members` (`member_id`) ON DELETE SET NULL,
  CONSTRAINT `fk_users_role` FOREIGN KEY (`role`) REFERENCES `roles` (`role_name`) ON DELETE RESTRICT ON UPDATE CASCADE
) ENGINE=InnoDB AUTO_INCREMENT=205 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `users`
--

LOCK TABLES `users` WRITE;
/*!40000 ALTER TABLE `users` DISABLE KEYS */;
INSERT INTO `users` VALUES (1,'Admin','Demo Account Admin','AQAAAAIAAYagAAAAEPElf6/D/PaQzm3FN6sjngwFulX4NVFW4x+RYtHMF15kcSKdA1HW70PcKOsY4qfahQ==','0d6e39b0d19f4da19c54b07f6db59016','Admin',NULL,0,'2026-12-02 22:58:05'),(2,'demo.admin','Demo Administrator','AQAAAAIAAYagAAAAEDceNYNR1KtKYTmGeUV60h8OyYPI4xvRDv95gdKEyIWqOH85bAYBHp1esHpZNmkoOg==','UNSET','Admin',NULL,1,'2026-12-02 22:58:05'),(3,'demo.membership','Demo Membership Officer','AQAAAAIAAYagAAAAEOAbPoEZioBtdjEb/zZUaXX3xmpAP0LFAmaqqmazgrJ5gXPB/7OE5eBVJ1YUtH2ijA==','UNSET','Membership Officer',NULL,1,'2026-12-02 22:58:05'),(4,'demo.activity','Demo Activity Coordinator','AQAAAAIAAYagAAAAEBKGEo8MeV0Dvf69OzypAgLHFho1pLJ9NiXdInE7u6H/MKcVHdb6ZZSfHk1JtZQCtw==','UNSET','Activity Coordinator',NULL,1,'2026-12-02 22:58:05'),(5,'demo.attendance','Demo Attendance Officer','AQAAAAIAAYagAAAAELXEppUQfHcWIgTg8eWn6kKRxGxv0lPNrCJZUCab6F98p3mKMgrIwe+qh5hGXkDowA==','UNSET','Attendance Officer',NULL,1,'2026-12-02 22:58:06'),(6,'demo.finance','Demo Finance Officer','AQAAAAIAAYagAAAAEBlrxwJQvOKvhCJ9ww75cwx43a1ZwPN8APYOe978ox/xe5BU5zeQV7FLxRTBQqRoew==','UNSET','Finance Officer',NULL,1,'2026-12-02 22:58:06'),(7,'demo.event','Demo Event Coordinator','AQAAAAIAAYagAAAAEM1yd12I4xGbAr42eV11j+r7J1KJ1yyI4hNS0OpnQxKLj/XHXIYTuv0iaWRKKmTegg==','UNSET','Event Coordinator',NULL,1,'2026-12-02 22:58:06'),(8,'demo.management','Demo Management','AQAAAAIAAYagAAAAENMn9dcshap3+YPrEPpP/4sXgWKIiTfYFWc0n6DMYsD97gOLsKVmvI7nEAJ7TQBRzg==','UNSET','Management',NULL,1,'2026-12-02 22:58:06');
/*!40000 ALTER TABLE `users` ENABLE KEYS */;
UNLOCK TABLES;
/*!40103 SET TIME_ZONE=@OLD_TIME_ZONE */;

/*!40101 SET SQL_MODE=@OLD_SQL_MODE */;
/*!40014 SET FOREIGN_KEY_CHECKS=@OLD_FOREIGN_KEY_CHECKS */;
/*!40014 SET UNIQUE_CHECKS=@OLD_UNIQUE_CHECKS */;
/*!40101 SET CHARACTER_SET_CLIENT=@OLD_CHARACTER_SET_CLIENT */;
/*!40101 SET CHARACTER_SET_RESULTS=@OLD_CHARACTER_SET_RESULTS */;
/*!40101 SET COLLATION_CONNECTION=@OLD_COLLATION_CONNECTION */;
/*!40111 SET SQL_NOTES=@OLD_SQL_NOTES */;

-- Dump completed on 2026-12-09  2:34:30
