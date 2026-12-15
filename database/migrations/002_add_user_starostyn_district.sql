-- Requires 001_add_starostyn_districts.sql to be applied first.
-- Existing accounts remain unassigned until their district is confirmed.

ALTER TABLE `users`
    ADD COLUMN `starostyn_district_id` INT NULL AFTER `community_id`,
    ADD KEY `ix_users_starostyn_district_community`
        (`starostyn_district_id`, `community_id`),
    ADD CONSTRAINT `chk_users_district_requires_community`
        CHECK (`starostyn_district_id` IS NULL OR `community_id` IS NOT NULL),
    ADD CONSTRAINT `fk_users_starostyn_district_community`
        FOREIGN KEY (`starostyn_district_id`, `community_id`)
        REFERENCES `starostyn_districts` (`id`, `community_id`)
        ON DELETE RESTRICT;

-- Rollback (run manually only if the migration must be reverted):
-- ALTER TABLE `users`
--     DROP FOREIGN KEY `fk_users_starostyn_district_community`,
--     DROP CHECK `chk_users_district_requires_community`,
--     DROP INDEX `ix_users_starostyn_district_community`,
--     DROP COLUMN `starostyn_district_id`;
