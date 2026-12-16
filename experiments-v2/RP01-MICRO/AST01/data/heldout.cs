namespace AstExam {
  public sealed class Questions {
    public int H(int x) {
      x += 2001;
      x -= 2002;
      if (x > 2003) { x += 2004; }
      return x;
    }
  }
}
