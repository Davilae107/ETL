@echo off
echo.
echo                ANÁLISIS DE VENTAS - DATA WAREHOUSE
echo.
sqlcmd -S localhost -d SalesAnalysisDB -i "Scripts\SalesAnalysis.sql" -W -s"," -w 1000
pause
