//@category SourceRecovery
import ghidra.app.decompiler.DecompInterface;
import ghidra.app.decompiler.DecompileOptions;
import ghidra.app.decompiler.DecompileResults;
import ghidra.program.model.listing.Function;
import ghidra.program.model.listing.FunctionIterator;
import java.io.BufferedWriter;
import java.io.File;
import java.io.IOException;
import java.io.FileWriter;
import java.io.PrintWriter;

public class ExportDecompilation extends ghidra.app.script.GhidraScript {
  @Override
  public void run() throws Exception {
    String[] args = getScriptArgs();
    if (args.length < 1) throw new IllegalArgumentException("Output directory argument required");
    File dir = new File(args[0]);
    if (!dir.exists() && !dir.mkdirs()) throw new IOException("Could not create " + dir);
    File codeFile = new File(dir, currentProgram.getName() + ".decompiled.c");
    File indexFile = new File(dir, currentProgram.getName() + ".functions.tsv");
    DecompInterface decomp = new DecompInterface();
    decomp.setOptions(new DecompileOptions());
    decomp.toggleCCode(true);
    decomp.toggleSyntaxTree(false);
    decomp.openProgram(currentProgram);
    int seen = 0, ok = 0, failed = 0, skipped = 0;
    try (BufferedWriter code = new BufferedWriter(new FileWriter(codeFile));
         PrintWriter index = new PrintWriter(new BufferedWriter(new FileWriter(indexFile)))) {
      index.println("address\tname\tstatus\tmessage");
      FunctionIterator functions = currentProgram.getFunctionManager().getFunctions(true);
      while (functions.hasNext() && !monitor.isCancelled()) {
        Function function = functions.next();
        seen++;
        String address = function.getEntryPoint().toString();
        String name = function.getName().replace('\t', ' ').replace('\n', ' ');
        if (function.isExternal() || function.isThunk()) {
          skipped++;
          index.println(address + "\t" + name + "\tskipped\texternal-or-thunk");
          continue;
        }
        DecompileResults result = decomp.decompileFunction(function, 2, monitor);
        if (result != null && result.decompileCompleted() && result.getDecompiledFunction() != null) {
          code.write("\n/* FUNCTION " + address + " " + name.replace("*/", "*") + " */\n");
          code.write(result.getDecompiledFunction().getC());
          code.write("\n");
          ok++;
          index.println(address + "\t" + name + "\tdecompiled\t");
        } else {
          failed++;
          String message = result == null ? "no-result" : result.getErrorMessage();
          if (message == null) message = "decompile-failed";
          index.println(address + "\t" + name + "\tfailed\t" + message.replace('\t', ' ').replace('\n', ' '));
        }
        if ((seen % 250) == 0) println("PROGRESS=" + seen + "/" + currentProgram.getFunctionManager().getFunctionCount() + " decompiled=" + ok + " failed=" + failed);
      }
    } finally {
      decomp.dispose();
    }
    println("RESULT seen=" + seen + " decompiled=" + ok + " failed=" + failed + " skipped=" + skipped);
    println("CODE=" + codeFile.getAbsolutePath());
    println("INDEX=" + indexFile.getAbsolutePath());
  }
}
