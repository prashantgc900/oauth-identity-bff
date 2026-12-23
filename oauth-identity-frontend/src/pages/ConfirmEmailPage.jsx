import { useEffect, useRef, useState } from "react";
import { Link, useSearchParams } from "react-router";
import { confirmEmailApi } from "../api/authApi";

export default function ConfirmEmailPage() {
  const [searchParams] = useSearchParams();
  const [isLoading, setIsLoading] = useState(false);
  const [message, setMessage] = useState("");
  const [error, setError] = useState("");
  const userId = searchParams.get("userId") ?? "";
  const token = searchParams.get("token") ?? "";
  const hasRequested = useRef(false);

  useEffect(() => {
    if (!userId || !token) {
      setError("Confirmation Link is Invalid");
      return;
    }

    if (hasRequested.current) {
      return;
    }

    hasRequested.current = true;

    const confirmEmail = async () => {
      setIsLoading(true);
      setMessage("");
      setError("");

      try {
        const response = await confirmEmailApi(userId, token);
        setMessage(response.message);
      } catch (error) {
        console.error(error);
        setError(error.response?.data?.detail ?? "Error in confirming email");
      } finally {
        setIsLoading(false);
      }
    };

    confirmEmail();
  }, [userId, token]);

  return (
    <main>
      <h1>Confirm Email Page</h1>
      {isLoading && <p>Confirming Email...</p>}
      {message && <p role="status">{message}</p>}
      {error && <p role="alert">{error}</p>}
      <Link to={"/login"}>Go To Login</Link>
    </main>
  );
}
