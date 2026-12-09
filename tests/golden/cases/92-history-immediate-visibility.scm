# 92-history-immediate-visibility: Test that HISTORY.LOG appears in DIR immediately after creation
nologin
expect login:
sendlf root
prompt
send DIR
prompt
send ECHO test1
prompt
send DIR
prompt
send LOGOUT