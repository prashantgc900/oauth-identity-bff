import { useEffect, useRef, useState } from "react";
import { Link, useSearchParams } from "react-router";
import { confirmEmailApi } from "../api/authApi";
import "../styles/card.css";
import "../styles/feedback.css";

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
    <main className="auth-card confirm-email-page">
      <h1>Confirm Email Page</h1>
      {isLoading && <p className="page-message">Confirming Email...</p>}
      {message && (
        <p className="status" role="status">
          {message}
        </p>
      )}
      {error && (
        <p className="alert" role="alert">
          {error}
        </p>
      )}
      <Link to={"/login"}>Go To Login</Link>
    </main>
  );
}
