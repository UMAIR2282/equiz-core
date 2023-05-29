using ClosedXML.Excel;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;

public class ExcelGenerator
{
    public static void GenerateExcelFromJson(string jsonData, string filePath)
    {
        // Load the JSON data into a JArray
        JArray jsonArray = JArray.Parse(jsonData);

        // Create a new workbook
        using (var workbook = new XLWorkbook())
        {
            // Create a new worksheet
            var worksheet = workbook.Worksheets.Add("Data");

            // Generate the Excel columns
            GenerateExcelColumns(jsonArray, worksheet);

            // Write the JSON data to the Excel worksheet
            WriteJsonDataToWorksheet(jsonArray, worksheet);

            // Auto-fit the columns
            worksheet.Columns().AdjustToContents();

            // Save the workbook
            workbook.SaveAs(filePath);
        }
    }

    private static void GenerateExcelColumns(JArray jsonArray, IXLWorksheet worksheet, string parentPropertyName = "")
    {
        if (jsonArray.Count == 0)
            return;

        var firstItem = jsonArray[0];

        if (firstItem is JObject firstObject)
        {
            foreach (var property in firstObject.Properties())
            {
                string propertyName = string.IsNullOrEmpty(parentPropertyName)
                    ? property.Name
                    : $"{parentPropertyName}.{property.Name}";

                if (property.Value is JArray nestedArray)
                {
                    GenerateExcelColumns(nestedArray, worksheet, propertyName);
                }
                else
                {
                    worksheet.Cell(1, worksheet.ColumnCount() + 1).Value = propertyName;
                }
            }
        }
    }

    private static void WriteJsonDataToWorksheet(JArray jsonArray, IXLWorksheet worksheet)
    {
        int row = 2;

        foreach (var item in jsonArray)
        {
            WriteJsonItemToWorksheet(item, worksheet, ref row);
        }
    }

    private static void WriteJsonItemToWorksheet(JToken jsonItem, IXLWorksheet worksheet, ref int row, string parentPropertyName = "")
    {
        if (jsonItem is JObject jsonObject)
        {
            foreach (var property in jsonObject.Properties())
            {
                string propertyName = string.IsNullOrEmpty(parentPropertyName)
                    ? property.Name
                    : $"{parentPropertyName}.{property.Name}";

                if (property.Value is JArray nestedArray)
                {
                    int nestedArrayRowCount = nestedArray.Count;

                    for (int i = 0; i < nestedArrayRowCount; i++)
                    {
                        WriteJsonItemToWorksheet(nestedArray[i], worksheet, ref row, propertyName);
                    }
                }
                else
                {
                    worksheet.Cell(row, GetColumnIndex(propertyName)).Value = property.Value.ToString();
                }
            }
        }

        row++;
    }

    private static int GetColumnIndex(string columnName)
    {
        int index = 1;
        int power = 1;

        for (int i = columnName.Length - 1; i >= 0; i--)
        {
            char c = columnName[i];
            int value = (int)(c - 'A' + 1) * power;
            index += value;
            power *= 26;
        }

        return index;
    }
}
