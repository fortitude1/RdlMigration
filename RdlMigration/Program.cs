// Copyright (c) 2019 Microsoft Corporation. All Rights Reserved.
// Licensed under the MIT License (MIT)

using System;
using System.IO;
using System.Linq;

namespace RdlMigration
{
    class Program
    {
        public static void Main(string[] args)
        {
            if (args.Length >= 2 && args[0].Equals("--local", StringComparison.OrdinalIgnoreCase))
            {
                string inputPath = args[1];
                string outputFolder = args.Length >= 3 ? args[2] : "output";
                var app = new ConvertRDL();
                try
                {
                    if (Directory.Exists(inputPath))
                    {
                        app.ConvertLocalFolder(inputPath, outputFolder);
                    }
                    else if (File.Exists(inputPath))
                    {
                        app.ConvertLocalFile(inputPath, outputFolder);
                    }
                    else
                    {
                        Console.WriteLine($"Error: '{inputPath}' is not a valid file or directory.");
                        DisplayUsage();
                    }
                }
                catch (Exception e)
                {
                    Console.WriteLine(e.Message);
                    Console.Read();
                }
            }
            else if (args.Count() == 4)
            {
                var app = new ConvertRDL();
                try
                {
                    app.ConvertFolder(args[0], args[1], args[2], args[3]);
                }
                catch (Exception e)
                {
                    Console.WriteLine(e.Message);
                    Console.Read();
                }
            }
            else
            {
                DisplayUsage();
            }

            return;
        }

        private static void DisplayUsage()
        {
            Console.WriteLine(@"
Local file conversion (no SSRS/Power BI connection required):
  RdlMigration --local <inputPath> [outputFolder]

  <inputPath>    Path to a single .rdl file, or a folder containing .rdl files.
  [outputFolder] Where to write converted files (default: 'output').

  Companion files resolved from the same directory as each .rdl:
    Shared data sources  -> <name>.rds
    Shared datasets      -> <name>.rsd

  Example (single file):
    RdlMigration --local C:\Reports\SalesReport.rdl
  Example (folder):
    RdlMigration --local C:\Reports C:\Reports\Converted

SSRS to Power BI (requires live connections):
  RdlMigration <baseUrlEndpoint> <filePath> <workspaceName> <clientId>

  Example:
    RdlMigration http://basepath/reportserver /Report_test/test01 MyWorkspace client_id");
            return;
        }
    }
}
