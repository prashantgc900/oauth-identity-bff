import { useNavigate } from "react-router";
import { useAuth } from "../context/AuthContext";
import { useState } from "react";
import "../styles/card.css";
import "../styles/form.css";
import "../styles/feedback.css";
import "./Dashboard.css";

export default function Dashboard() {
  const { user, logout } = useAuth();
  const [error, setError] = useState("");
  const [isLoggingOut, setIsLoggingOut] = useState(false);
  const navigate = useNavigate();

  const handleLogOut = async () => {
    setIsLoggingOut(true);
    setError("");

    try {
      await logout();
      navigate("/login");
    } catch (error) {
      console.error(error);
      setError(error.response?.data?.detail ?? "Logout failed");
    } finally {
      setIsLoggingOut(false);
    }
  };

  return (
    <div className="auth-card dashboard-card">
      <h1>Welcome, {user.name}</h1>
      <pre className="user-details">{JSON.stringify(user, null, 2)}</pre>
      <button
        className="btn btn-primary"
        onClick={handleLogOut}
        type="button"
        disabled={isLoggingOut}
      >
        {isLoggingOut ? "Logging Out..." : "Log Out"}
      </button>
      {error && (
        <p className="alert" role="alert">
          {error}
        </p>
      )}
    </div>
  );
}
