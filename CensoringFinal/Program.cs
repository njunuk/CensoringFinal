using System.Collections.Concurrent;
using System.Diagnostics.Metrics;
using System.IO;
using System.Linq.Expressions;

class Program
{
    static void GetFiles(string path, ConcurrentBag<string> list) //конкурент баг якийсь тому що меня сказали що ліст поганий для мульти тредінга
    {
        try
        {
            Parallel.ForEach(Directory.GetFiles(path), x =>
            {
                list.Add(x);
            });

            foreach (var x in Directory.EnumerateDirectories(path))  //щоб сабдиректоріі не займали занадтобагато файлів
            {
                GetFiles(x, list);
            }
        }
        catch
        {
            Console.WriteLine("Access denied / GetFiles");
        }
    }
    public static void Main(string[] args)
    {
        List<string> words = new List<string>();
        Console.Write("Input 1 to manually enter words, 2 to enter from file: ");
        int ch1 = int.Parse(Console.ReadLine());
        if (ch1 == 1)
        {
            Console.Write("Enter words to censor separated by space: ");
            string wordsinp = Console.ReadLine();
            string[] wordsinpl = wordsinp.Split(' ');
            foreach (string word in wordsinpl)
            {
                words.Add(word);
            }
        }
        if (ch1 == 2)
        {
            Console.Write("Enter path of the file with words to censor separated by space: ");
            string path = Console.ReadLine();
            using (StreamReader sr = new StreamReader(path))
            {
                string line;
                while ((line = sr.ReadLine()) != null)
                {
                    Console.WriteLine(line);
                    string[] wordsinpl = line.Split(' ');
                    foreach (string word in wordsinpl)
                    {
                        words.Add(word);
                    }
                }
            }
        }
        List<int> wordcounter = new List<int>();
        foreach (string word in words)
        {
            wordcounter.Add(0);
        }
        Console.Write("Enter path of the output file: ");
        string opath = Console.ReadLine();
        File.Create(opath + "/" + "_STATISTICS.txt");

        ConcurrentBag<string> files = new ConcurrentBag<string>();
        string[] drives = Environment.GetLogicalDrives();
        foreach (string drive in drives)
        {
            GetFiles(drive, files);
        }
        Parallel.ForEach(files, file => //foreach file in c
        {
            if (Path.GetExtension(file) == ".txt") //if is .txt
            {
                using (StreamReader reader = new StreamReader(file)) //read it
                {
                    bool flagged = false;
                    string line;
                    string censorline;
                    int counter = 0;
                    using (StreamWriter sw = new StreamWriter(opath + "/" + Path.GetFileName(file) + "_CENSORED.txt", append: false)) //start writing
                    {
                        while ((line = reader.ReadLine()) != null)
                        {
                            string newline = line;
                            foreach (string word in words)
                            {
                                if (newline.Contains(word))
                                {
                                    flagged = true; //if found word flagged
                                    newline = newline.Replace(word, "*******"); //replace word
                                    int eid = words.IndexOf(word);
                                    wordcounter[eid] += 1;
                                    counter++;
                                }
                            }
                            sw.WriteLine(newline); //foreach line copy to censor file, with censor
                        }
                        if (flagged) //if flagged copy original and keep censor, + report to statistics
                        {
                            File.Copy(file, opath + "/" + Path.GetFileName(file), true); //copy original
                            using (StreamWriter ssw = new StreamWriter(opath + "/" + "_STATISTICS.txt", append: true)) //write info to statistics
                            {
                                FileInfo fi = new FileInfo(file); //get fileinfo
                                ssw.WriteLine(fi.FullName + " / " + fi.Length / 1000 + "KB / found words: " + counter); //write to ststistics path + size + number of censors
                            }
                        }
                        if (!flagged) //else delete censor
                        {
                            File.Delete(opath + "/" + Path.GetFileName(file) + "_CENSORED.txt"); //censored original
                        }
                    }
                }
            }
        });
        using (StreamWriter sw = new StreamWriter(opath + "/" + "_STATISTICS.txt", append: true)) //top10 to statistics
        {
            var sorted = words.Zip(wordcounter, (word, count) => new { word, count }).OrderByDescending(x => x.count).ToList();
            words = sorted.Select(x => x.word).ToList();
            wordcounter = sorted.Select(x => x.count).ToList();
            sw.WriteLine("=--Top 10 banned words--=");
            if (words.Count < 10)
            {
                for (int i = 0; i <= words.Count; i++)
                {
                    sw.WriteLine(words[i] + " - " + wordcounter[i]);
                }
            }
            else
            {
                for (int i = 0; i <= 10; i++)
                {
                    sw.WriteLine(words[i] + " - " + wordcounter[i]);
                }
            }
        }
        Console.WriteLine("=-Results-=");
        using (StreamReader reader = new StreamReader(opath + "/" + "_STATISTICS.txt"))
        {
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                Console.WriteLine(line);
            }
        }
    }
}