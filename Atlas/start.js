if (demoMode) {
  g = Number(demoGrade)
  data.grade = g
  chapters = courses(g)
  topic = 0
  taskView(2)
} else {
  home()
}
