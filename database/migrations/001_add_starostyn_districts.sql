-- CloudComBook migration 001
-- Adds starostyn districts between communities and villages.
-- Prepared only: this file has not been applied to any database.
-- Existing villages are intentionally left with starostyn_district_id = NULL.
-- Populate district assignments only after an authoritative mapping is available.

CREATE TABLE `starostyn_districts` (
    `id` INT NOT NULL AUTO_INCREMENT,
    `community_id` INT NOT NULL,
    `name` VARCHAR(200) NOT NULL,
    PRIMARY KEY (`id`),
    UNIQUE KEY `uq_starostyn_districts_community_name` (`community_id`, `name`),
    UNIQUE KEY `uq_starostyn_districts_id_community` (`id`, `community_id`),
    CONSTRAINT `fk_starostyn_districts_community`
        FOREIGN KEY (`community_id`) REFERENCES `communities` (`id`)
        ON UPDATE CASCADE
        ON DELETE RESTRICT
) ENGINE=InnoDB
  DEFAULT CHARACTER SET=utf8mb4
  COLLATE=utf8mb4_0900_ai_ci;

ALTER TABLE `villages`
    ADD COLUMN `starostyn_district_id` INT NULL AFTER `community_id`,
    ADD KEY `ix_villages_starostyn_district_community`
        (`starostyn_district_id`, `community_id`),
    ADD CONSTRAINT `chk_villages_district_requires_community`
        CHECK (`starostyn_district_id` IS NULL OR `community_id` IS NOT NULL),
    ADD CONSTRAINT `fk_villages_starostyn_district_community`
        FOREIGN KEY (`starostyn_district_id`, `community_id`)
        REFERENCES `starostyn_districts` (`id`, `community_id`)
        ON DELETE RESTRICT;

-- Rollback (run manually, only if the migration must be reverted):
-- ALTER TABLE `villages`
--     DROP FOREIGN KEY `fk_villages_starostyn_district_community`,
--     DROP CHECK `chk_villages_district_requires_community`,
--     DROP INDEX `ix_villages_starostyn_district_community`,
--     DROP COLUMN `starostyn_district_id`;
-- DROP TABLE `starostyn_districts`;
