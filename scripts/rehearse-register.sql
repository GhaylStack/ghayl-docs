-- Disposable docsqa only. Requires DbMigrator apply --seed. Use once per empty rehearsal.
\set ON_ERROR_STOP on
BEGIN;
DO $$ BEGIN IF current_database() <> 'docsqa' THEN RAISE EXCEPTION 'Disposable db only'; END IF; END $$;
INSERT INTO workflows."Definitions" ("Id","TenantId","FamilyId","Version","UnitId","Name","PreventSelfApproval","Active","StepsJson","CreatedOnUtc")
VALUES (uuidv7(),'docs-bench',uuidv7(),1,uuidv7(),'QA',true,true,'[]',now());
CREATE TEMP TABLE sample AS SELECT generate_series(1,10000) n, uuidv7() rid, uuidv7() lid;
INSERT INTO workflows."Requests" ("Id","TenantId","VersionId","UnitId","RequesterId","Subject","SourceType","SourceId","Status","Step","Revision","CreatedOnUtc")
SELECT rid,'docs-bench',d."Id",d."UnitId",d."FamilyId",'خطاب رقم '||n,'GhaylDocs',lid::text,'Draft',0,1,now() FROM sample CROSS JOIN workflows."Definitions" d WHERE d."TenantId"='docs-bench';
INSERT INTO workflows."Letters" ("Id","TenantId","RequestId","SubmissionKey","RequesterId","Party","Reference","Number","RegisterYear","Sequence","Outgoing","Classification","SearchText","ResponseRequired","Acknowledged","Closed","Due","CreatedOnUtc")
SELECT lid,'docs-bench',rid,uuidv7(),r."RequesterId",'QA','00017','IN-2026-'||lpad(n::text,6,'0'),2026,n,false,'Legal',r."Subject",true,false,false,date '2026-12-31',now() FROM sample JOIN workflows."Requests" r ON rid=r."Id";
INSERT INTO workflows."Decisions" ("Id","TenantId","RequestId","Revision","Action","Status","Step","ActorId","At","CreatedOnUtc")
SELECT uuidv7(),'docs-bench',"RequestId",1,'Create','Draft',0,"RequesterId",now(),now() FROM workflows."Letters" WHERE "TenantId"='docs-bench';
COMMIT;
ANALYZE workflows."Letters";
EXPLAIN ANALYZE SELECT "Id" FROM workflows."Letters" WHERE "TenantId"='docs-bench' AND "Number"='IN-2026-009999';
EXPLAIN ANALYZE SELECT "Id" FROM workflows."Letters" WHERE "TenantId"='docs-bench' AND "SearchText" LIKE '%خطاب رقم 9999%' LIMIT 100;
