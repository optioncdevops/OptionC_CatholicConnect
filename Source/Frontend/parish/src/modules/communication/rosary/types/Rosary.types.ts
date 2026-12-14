/** One mystery of one set (`RosaryMysteryResult`): the set number (1 Joyful, 2 Sorrowful, 3 Glorious, 4 Luminous), its position from 1 to 5, the title and the fruit. */
export interface RosaryMystery {
  setNo: number
  setName: string
  position: number
  title: string
  fruit: string
}

/** One prayer of the Rosary (`RosaryPrayerResult`): its code (`HailMary`), the title and the full text. */
export interface RosaryPrayer {
  code: string
  title: string
  body: string
}

/** The answer of `GetRosary` (`RosaryResult`): the mysteries of the four sets and the prayers. */
export interface RosaryData {
  mysteries: RosaryMystery[]
  prayers: RosaryPrayer[]
}

/** One bead of the guide: what is shown (title, optional caption and text) and the prayer code it repeats, if any. */
export interface RosaryStep {
  key: string
  title: string
  caption: string
  text: string
  /** The prayer code (`HailMary`, `OurFather`) of a prayer that is said many times; `''` for a step that is said once. */
  repeatCode: string
  /** More prayers said on the same bead and shown on the same page (the Apostles' Creed under the Sign of the Cross, the Fatima Prayer after the Glory Be); `repeated` is true when the prayer already appeared on an earlier page. */
  more: readonly { title: string; text: string; repeated: boolean }[]
}

/** One gathering of the parish rosary (`RosaryGatheringResult`): the title, the day and time as text and a short tag. */
export interface RosaryGathering {
  id: number
  title: string
  whenText: string
  tag: string
}
