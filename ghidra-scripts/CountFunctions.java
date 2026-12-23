//@category SourceRecovery
import ghidra.app.script.GhidraScript;
public class CountFunctions extends GhidraScript {
  @Override
  public void run() throws Exception {
    println("PROGRAM=" + currentProgram.getName());
    println("FUNCTION_COUNT=" + currentProgram.getFunctionManager().getFunctionCount());
    println("LANGUAGE=" + currentProgram.getLanguageID());
  }
}
