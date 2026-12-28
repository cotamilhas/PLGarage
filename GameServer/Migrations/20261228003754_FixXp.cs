using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GameServer.Migrations
{
    /// <inheritdoc />
    public partial class FixXp : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS `BeforeUsersUpdate`");
            migrationBuilder.Sql(@"CREATE TRIGGER `BeforeUsersUpdate` BEFORE UPDATE ON `Users` FOR EACH ROW BEGIN
	SET NEW.CreatorPointsPSV = NEW.CharacterCreatorPointsPSV+NEW.KartCreatorPointsPSV+NEW.TrackCreatorPointsPSV;
	SET NEW.CreatorPointsPSP = NEW.CharacterCreatorPointsPSP+NEW.KartCreatorPointsPSP+NEW.TrackCreatorPointsPSP;
	SET NEW.CreatorPointsPS3 = NEW.CharacterCreatorPointsPS3+NEW.KartCreatorPointsPS3+NEW.TrackCreatorPointsPS3;
	SET NEW.CreatorPointsThisWeekPSV = NEW.CharacterCreatorPointsThisWeekPSV+NEW.KartCreatorPointsThisWeekPSV+NEW.TrackCreatorPointsThisWeekPSV;
	SET NEW.CreatorPointsThisWeekPSP = NEW.CharacterCreatorPointsThisWeekPSP+NEW.KartCreatorPointsThisWeekPSP+NEW.TrackCreatorPointsThisWeekPSP;
	SET NEW.CreatorPointsThisWeekPS3 = NEW.CharacterCreatorPointsThisWeekPS3+NEW.KartCreatorPointsThisWeekPS3+NEW.TrackCreatorPointsThisWeekPS3;
	SET NEW.CreatorPointsLastWeekPSV = NEW.CharacterCreatorPointsLastWeekPSV+NEW.KartCreatorPointsLastWeekPSV+NEW.TrackCreatorPointsLastWeekPSV;
	SET NEW.CreatorPointsLastWeekPSP = NEW.CharacterCreatorPointsLastWeekPSP+NEW.KartCreatorPointsLastWeekPSP+NEW.TrackCreatorPointsLastWeekPSP;
	SET NEW.CreatorPointsLastWeekPS3 = NEW.CharacterCreatorPointsLastWeekPS3+NEW.KartCreatorPointsLastWeekPS3+NEW.TrackCreatorPointsLastWeekPS3;

	SET NEW.TotalXPPSV = NEW.CharacterCreatorPointsPSV+NEW.KartCreatorPointsPSV+NEW.TrackCreatorPointsPSV+NEW.ExperiencePointsPSV;
	SET NEW.TotalXPPSP = NEW.CharacterCreatorPointsPSP+NEW.KartCreatorPointsPSP+NEW.TrackCreatorPointsPSP+NEW.ExperiencePointsPSP;
	SET NEW.TotalXPPS3 = NEW.CharacterCreatorPointsPS3+NEW.KartCreatorPointsPS3+NEW.TrackCreatorPointsPS3+NEW.ExperiencePointsPS3;
	SET NEW.TotalXPThisWeekPSV = NEW.CharacterCreatorPointsThisWeekPSV+NEW.KartCreatorPointsThisWeekPSV+NEW.TrackCreatorPointsThisWeekPSV+NEW.ExperiencePointsThisWeekPSV;
	SET NEW.TotalXPThisWeekPSP = NEW.CharacterCreatorPointsThisWeekPSP+NEW.KartCreatorPointsThisWeekPSP+NEW.TrackCreatorPointsThisWeekPSP+NEW.ExperiencePointsThisWeekPSP;
	SET NEW.TotalXPThisWeekPS3 = NEW.CharacterCreatorPointsThisWeekPS3+NEW.KartCreatorPointsThisWeekPS3+NEW.TrackCreatorPointsThisWeekPS3+NEW.ExperiencePointsThisWeekPS3;
	SET NEW.TotalXPLastWeekPSV = NEW.CharacterCreatorPointsLastWeekPSV+NEW.KartCreatorPointsLastWeekPSV+NEW.TrackCreatorPointsLastWeekPSV+NEW.ExperiencePointsLastWeekPSV;
	SET NEW.TotalXPLastWeekPSP = NEW.CharacterCreatorPointsLastWeekPSP+NEW.KartCreatorPointsLastWeekPSP+NEW.TrackCreatorPointsLastWeekPSP+NEW.ExperiencePointsLastWeekPSP;
	SET NEW.TotalXPLastWeekPS3 = NEW.CharacterCreatorPointsLastWeekPS3+NEW.KartCreatorPointsLastWeekPS3+NEW.TrackCreatorPointsLastWeekPS3+NEW.ExperiencePointsLastWeekPS3;
END");

            migrationBuilder.Sql("DROP TRIGGER IF EXISTS `AfterCreationPointsUpdate`");
            migrationBuilder.Sql(@"CREATE TRIGGER `AfterCreationPointsUpdate` AFTER UPDATE ON `PlayerCreationPoints` FOR EACH ROW BEGIN
	IF (OLD.PlayerCreationId <> NEW.PlayerCreationId) THEN
		CALL UpdatePlayerCreationPoints(OLD.PlayerCreationId);
	END IF;
	CALL UpdatePlayerCreationPoints(NEW.PlayerCreationId);

	IF (OLD.PlayerId <> NEW.PlayerId OR OLD.Platform <> NEW.Platform OR OLD.Type <> NEW.Type) THEN
		IF (OLD.Type = 7) THEN
			CALL UpdateUserKartCreatorPoints(OLD.PlayerId, OLD.Platform);
		ELSEIF (OLD.Type = 6) THEN
			CALL UpdateUserCharacterCreatorPoints(OLD.PlayerId, OLD.Platform);
		ELSE
			CALL UpdateUserTrackCreatorPoints(OLD.PlayerId, OLD.Platform);
		END IF;
	END IF;

	IF (NEW.Type = 7) THEN
		CALL UpdateUserKartCreatorPoints(NEW.PlayerId, NEW.Platform);
	ELSEIF (NEW.Type = 6) THEN
		CALL UpdateUserCharacterCreatorPoints(NEW.PlayerId, NEW.Platform);
	ELSE
		CALL UpdateUserTrackCreatorPoints(NEW.PlayerId, NEW.Platform);
	END IF;
END");

            migrationBuilder.Sql("DROP TRIGGER IF EXISTS `AfterExperiencePointsUpdate`");
            migrationBuilder.Sql(@"CREATE TRIGGER `AfterExperiencePointsUpdate` AFTER UPDATE ON `PlayerExperiencePoints` FOR EACH ROW BEGIN
	IF (OLD.PlayerId <> NEW.PlayerId OR OLD.Platform <> NEW.Platform) THEN
		CALL UpdateUserExperiencePoints(OLD.PlayerId, OLD.Platform);
	END IF;
	CALL UpdateUserExperiencePoints(NEW.PlayerId, NEW.Platform);
END");

            migrationBuilder.Sql("DROP TRIGGER IF EXISTS `AfterExperiencePointsDelete`");
            migrationBuilder.Sql(@"CREATE TRIGGER `AfterExperiencePointsDelete` AFTER DELETE ON `PlayerExperiencePoints` FOR EACH ROW BEGIN
	CALL UpdateUserExperiencePoints(OLD.PlayerId, OLD.Platform);
END");

            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS `RecalculateXp`");
            migrationBuilder.Sql(@"CREATE PROCEDURE `RecalculateXp`()
LANGUAGE SQL
NOT DETERMINISTIC
MODIFIES SQL DATA
SQL SECURITY DEFINER
BEGIN
	FOR player IN (SELECT UserId FROM Users) DO
		CALL UpdateUserCharacterCreatorPoints(player.UserId, 1);
		CALL UpdateUserCharacterCreatorPoints(player.UserId, 2);
		CALL UpdateUserCharacterCreatorPoints(player.UserId, 4);
		CALL UpdateUserKartCreatorPoints(player.UserId, 1);
		CALL UpdateUserKartCreatorPoints(player.UserId, 2);
		CALL UpdateUserKartCreatorPoints(player.UserId, 4);
		CALL UpdateUserTrackCreatorPoints(player.UserId, 1);
		CALL UpdateUserTrackCreatorPoints(player.UserId, 2);
		CALL UpdateUserTrackCreatorPoints(player.UserId, 4);
		CALL UpdateUserExperiencePoints(player.UserId, 1);
		CALL UpdateUserExperiencePoints(player.UserId, 2);
		CALL UpdateUserExperiencePoints(player.UserId, 4);
		UPDATE Users SET TotalXPPS3=TotalXPPS3+1 WHERE UserId=player.UserId;
	END FOR;
END");
            migrationBuilder.Sql("CALL `RecalculateXp`()");
            migrationBuilder.Sql("DROP PROCEDURE `RecalculateXp`");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER `AfterExperiencePointsDelete`");
            migrationBuilder.Sql("DROP TRIGGER `AfterExperiencePointsUpdate`");
            migrationBuilder.Sql("DROP TRIGGER `AfterCreationPointsUpdate`");
            migrationBuilder.Sql("DROP TRIGGER `BeforeUsersUpdate`");
            migrationBuilder.Sql(@"CREATE TRIGGER `BeforeUsersUpdate` BEFORE UPDATE ON `Users` FOR EACH ROW BEGIN
	SET NEW.CreatorPointsPSV = NEW.CharacterCreatorPointsPSV+NEW.KartCreatorPointsPSV+NEW.TrackCreatorPointsPSV;
	SET NEW.CreatorPointsPSP = NEW.CharacterCreatorPointsPSP+NEW.KartCreatorPointsPSP+NEW.TrackCreatorPointsPSP;
   	SET NEW.CreatorPointsPS3 = NEW.CharacterCreatorPointsPS3+NEW.KartCreatorPointsPS3+NEW.TrackCreatorPointsPS3;
   	SET NEW.CreatorPointsThisWeekPSV = NEW.CharacterCreatorPointsThisWeekPSV+NEW.KartCreatorPointsThisWeekPSV+NEW.TrackCreatorPointsThisWeekPSV;
   	SET NEW.CreatorPointsThisWeekPSP = NEW.CharacterCreatorPointsThisWeekPSP+NEW.KartCreatorPointsThisWeekPSP+NEW.TrackCreatorPointsThisWeekPSP;
   	SET NEW.CreatorPointsThisWeekPS3 = NEW.CharacterCreatorPointsThisWeekPS3+NEW.KartCreatorPointsThisWeekPS3+NEW.TrackCreatorPointsThisWeekPS3;
   	SET NEW.CreatorPointsLastWeekPSV = NEW.CharacterCreatorPointsLastWeekPSV+NEW.KartCreatorPointsLastWeekPSV+NEW.TrackCreatorPointsLastWeekPSV;
   	SET NEW.CreatorPointsLastWeekPSP = NEW.CharacterCreatorPointsLastWeekPSP+NEW.KartCreatorPointsLastWeekPSP+NEW.TrackCreatorPointsLastWeekPSP;
   	SET NEW.CreatorPointsLastWeekPS3 = NEW.CharacterCreatorPointsLastWeekPS3+NEW.KartCreatorPointsLastWeekPS3+NEW.TrackCreatorPointsLastWeekPS3;

   	SET NEW.TotalXPPSV = NEW.CreatorPointsPSV+NEW.ExperiencePointsPSV;
   	SET NEW.TotalXPPSP = NEW.CreatorPointsPSP+NEW.ExperiencePointsPSP;
   	SET NEW.TotalXPPS3 = NEW.CreatorPointsPS3+NEW.ExperiencePointsPS3;
   	SET NEW.TotalXPThisWeekPSV = NEW.CreatorPointsThisWeekPSV+NEW.ExperiencePointsThisWeekPSV;
   	SET NEW.TotalXPThisWeekPSP = NEW.CreatorPointsThisWeekPSP+NEW.ExperiencePointsThisWeekPSP;
   	SET NEW.TotalXPThisWeekPS3 = NEW.CreatorPointsThisWeekPS3+NEW.ExperiencePointsThisWeekPS3;
   	SET NEW.TotalXPLastWeekPSV = NEW.CreatorPointsLastWeekPSV+NEW.ExperiencePointsLastWeekPSV;
   	SET NEW.TotalXPLastWeekPSP = NEW.CreatorPointsLastWeekPSP+NEW.ExperiencePointsLastWeekPSP;
   	SET NEW.TotalXPLastWeekPS3 = NEW.CreatorPointsLastWeekPS3+NEW.ExperiencePointsLastWeekPS3;
END");
        }
    }
}
