/** One reading of the liturgy calendar (`LiturgyReadingResult`, the Acutis portal's readings, P46). */
export interface LiturgyReading {
  id: number
  liturgyDate: string
  title: string
  firstReading: string | null
  psalms: string | null
  secondReading: string | null
  alleluia: string | null
  gospel: string | null
  dayOfSpecial: string | null
  notes: string | null
}

/** One line of the reading dialog: the stable id, the label and the text. */
export interface LiturgyReadingLine {
  id: string
  label: string
  value: string
}