# Database migrations of WeFix: Liquibase applies db/changelog (EF Core migrations as SQL, scripts/migration-sql.sh).
# A one-off container before the API (showcase/docker-compose.yml, deploy/deploy.sh); the default command is "update".
# Connection from the environment: LIQUIBASE_COMMAND_URL, LIQUIBASE_COMMAND_USERNAME, LIQUIBASE_COMMAND_PASSWORD.
FROM liquibase/liquibase:5.0.4-alpine

# Liquibase 5 no longer bundles JDBC drivers.
RUN lpm add postgresql --global

COPY --chown=liquibase:liquibase changelog /liquibase/changelog

ENV LIQUIBASE_COMMAND_CHANGELOG_FILE=changelog/db.changelog-master.yaml \
    LIQUIBASE_SEARCH_PATH=/liquibase \
    LIQUIBASE_SHOW_BANNER=false

CMD ["update"]
