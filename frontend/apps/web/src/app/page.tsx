// Route the root entry point into the application sign-in flow.
import { redirect } from "next/navigation";

export default function HomePage() {
  redirect("/operations");
}
