# Changes for clients
- Omit SemesterId on section creation. The API selects the active semester at creation and checks the calendar on startup and every minute. Previous records remain inactive. The existing UTC rules are September–January, February–June and July–August. These are not synchronized to an external university calendar.
- Only the owning instructor receives JoinCode. Students join by code. Staff may enroll existing active students using add-by-email. Do not render internal routing keys in the UI.
- Both admin instructor creation routes and the admin student creation route skip registration email. Login requires a second factor. Self-registration still verifies email. Students can set a missing StudentNumber.
- Published exams require active membership, section and semester to start. EndTime is the last allowed start. Attempts get their full duration. Administrative closure and inactive enrollment/section/semester still restrict access.
- Writes and pending answer reads omit IsCorrect and EarnedMarks. Submission releases grading data. Coding scores remain provisional until manual grading. MySQL locks serialize starts per student and writes per attempt.
- Expiration blocks further answers immediately. A worker finalizes saved answers on startup and every 15 seconds, recording the deadline if processing is late. Repeated submissions are safe.
- The original MySQL migrations are included. MySqlConnector and EF Relational versions are explicitly pinned. Generated bin/obj and local IDE settings are excluded.
