using System;
using System.Linq;
using System.Reflection;

public static class ModuleSuite
{
    public static int Main()
    {
        int passed=0,failed=0;
        foreach(var type in typeof(ModuleSuite).Assembly.GetTypes().OrderBy(t=>t.FullName))
        {
            var entry=type.GetMethod("Main",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static);
            if(type==typeof(ModuleSuite)||entry==null)continue;
            try
            {
                var ret=entry.Invoke(null,entry.GetParameters().Length==0?null:new object[]{new string[0]});
                if(ret!=null&&(int)ret!=0)throw new Exception("non-zero exit");
                Console.WriteLine("OK "+type.FullName);
                passed++;
            }
            catch(Exception e)
            {
                Console.Error.WriteLine("FAIL "+type.FullName+" "+e.GetBaseException().Message);
                failed++;
            }
        }
        Console.WriteLine("Module tests passed="+passed+" failed="+failed);
        return passed==66&&failed==0?0:1;
    }
}
